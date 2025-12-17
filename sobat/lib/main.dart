// lib/main.dart
import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:get_storage/get_storage.dart';
import '/configs/app_pages.dart';
import '/configs/app_routes.dart';
import 'configs/network/network_controller.dart';
import 'configs/network/network_gate.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'configs/version/version_gate.dart';

// 🔥 Firebase & Notifikasi
import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'services/fcm_helper.dart'; // ✅ Helper token

Future<void> _firebaseMessagingBackgroundHandler(RemoteMessage message) async {
  await Firebase.initializeApp();
  debugPrint("📩 Pesan diterima (background): ${message.messageId}");
}

void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await GetStorage.init();

  // Lokalisasi
  Intl.defaultLocale = 'id_ID';
  await initializeDateFormatting('id_ID', null);

  // Controller jaringan global
  Get.put(NetworkController(), permanent: true);

  // 🔥 Inisialisasi Firebase
  await Firebase.initializeApp();
  FirebaseMessaging.onBackgroundMessage(_firebaseMessagingBackgroundHandler);

  // 🔔 Setup notifikasi lokal
  const androidInit = AndroidInitializationSettings('@mipmap/ic_launcher');
  const initSettings = InitializationSettings(android: androidInit);

  final flutterLocalNotificationsPlugin = FlutterLocalNotificationsPlugin();

  await flutterLocalNotificationsPlugin.initialize(
    initSettings,
    // 🔹 Handle klik notifikasi lokal (foreground)
    onDidReceiveNotificationResponse: (NotificationResponse response) {
      if (response.payload != null) {
        final data = jsonDecode(response.payload!);
        debugPrint("👆 Klik notifikasi lokal: $data");
        Get.toNamed('/${data['page']}');
      }
    },
  );
  runApp(
    MyApp(flutterLocalNotificationsPlugin: flutterLocalNotificationsPlugin),
  );
}

class MyApp extends StatefulWidget {
  final FlutterLocalNotificationsPlugin? flutterLocalNotificationsPlugin;

  const MyApp({Key? key, this.flutterLocalNotificationsPlugin})
    : super(key: key);

  @override
  State<MyApp> createState() => _MyAppState();
}

class _MyAppState extends State<MyApp> {
  @override
  void initState() {
    super.initState();
    _setupFirebaseMessaging();
  }

  /// 🔥 Setup FCM dan kirim token hanya jika user sudah login
  Future<void> _setupFirebaseMessaging() async {
    final messaging = FirebaseMessaging.instance;
    await messaging.requestPermission();

    // Ambil token
    final token = await messaging.getToken();
    debugPrint("🔥 Token FCM aktif: $token");

    // Coba kirim token ke backend (jika user sudah login)
    await _sendTokenIfLoggedIn();

    // Token diperbarui
    FirebaseMessaging.instance.onTokenRefresh.listen((_) async {
      await _sendTokenIfLoggedIn();
    });

    // Saat pesan datang (foreground)
    FirebaseMessaging.onMessage.listen(_showLocalNotification);

    // ✅ Saat user klik notifikasi dari background
    FirebaseMessaging.onMessageOpenedApp.listen((msg) {
      debugPrint("👆 Notifikasi diklik (background): ${msg.data}");
      _handleNotificationClick(msg.data);
    });

    // ✅ Saat app dibuka dari notifikasi (terminated)
    final initialMessage = await FirebaseMessaging.instance.getInitialMessage();
    if (initialMessage != null) {
      debugPrint("🚀 Dibuka dari terminated: ${initialMessage.data}");
      _handleNotificationClick(initialMessage.data);
    }
  }

  /// Kirim token ke backend hanya jika ID_CUST tersimpan
  Future<void> _sendTokenIfLoggedIn() async {
    final sp = await SharedPreferences.getInstance();
    final idCust = sp.getString('ID_CUST');

    if (idCust == null || idCust.isEmpty) {
      debugPrint('⚠️ User belum login, token tidak dikirim.');
      return;
    }

    debugPrint('✅ User login terdeteksi (ID_CUST=$idCust), kirim token...');
    await FcmHelper.sendTokenToBackend();
  }

  /// 🔔 Tampilkan notifikasi lokal saat foreground (tanpa redirect)
  void _showLocalNotification(RemoteMessage message) async {
    const androidDetails = AndroidNotificationDetails(
      'sobat_channel',
      'SOBAT Notifications',
      importance: Importance.high,
      priority: Priority.high,
    );

    const notifDetails = NotificationDetails(android: androidDetails);

    final payload = jsonEncode(message.data);

    await (widget.flutterLocalNotificationsPlugin ??
            FlutterLocalNotificationsPlugin())
        .show(
          0,
          message.notification?.title ?? "Notifikasi",
          message.notification?.body ?? "Ada pesan baru",
          notifDetails,
          payload: payload,
        );

    debugPrint(
      "📲 Notifikasi tampil (foreground): ${message.notification?.title}",
    );
  }

  /// Navigasi tujuan setelah user klik notifikasi
  void _handleNotificationClick(Map<String, dynamic> data) {
    Get.toNamed('/${data['page']}', arguments: data['promo_id']);
    debugPrint("ℹ️ Notifikasi tanpa aksi khusus: $data");
  }

  @override
  Widget build(BuildContext context) {
    return GetMaterialApp(
      debugShowCheckedModeBanner: false,
      title: 'SOBAT-AQUAPROOF',
      initialRoute: AppRoutes.SPLASH,
      getPages: AppPages.routes,

      // 🔴 PENTING: bungkus semua route dengan NetworkGate
      builder: (context, child) => VersionGate(
        child: NetworkGate(child: child ?? const SizedBox.shrink()),
      ),

      //      builder: (context, child) =>
      //        NetworkGate(child: child ?? const SizedBox.shrink()),

      // ⬇️ penting untuk widget bertema lokal (tanggal, picker, dsb)
      localizationsDelegates: const [
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      supportedLocales: const [Locale('id', 'ID'), Locale('en', 'US')],
    );
  }
}
