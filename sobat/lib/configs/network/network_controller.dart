// lib/core/network/network_controller.dart
import 'dart:async';
import 'package:get/get.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:http/http.dart' as http;
import 'package:internet_connection_checker_plus/internet_connection_checker_plus.dart';

class NetworkController extends GetxController {
  final isOnline = true.obs;

  StreamSubscription<InternetStatus>? _sub;
  Timer? _poll;

  @override
  void onInit() {
    super.onInit();
    _checkNow();

    if (kIsWeb) {
      // WEB: ping file lokal tiap 5 detik (aman dari CORS)
      _poll = Timer.periodic(const Duration(seconds: 5), (_) => _checkNow());
    } else {
      // MOBILE/DESKTOP: stream status + double-check akses internet
      _sub = InternetConnection().onStatusChange.listen((status) async {
        if (status == InternetStatus.connected) {
          isOnline.value = await InternetConnection().hasInternetAccess;
        } else {
          isOnline.value = false;
        }
      });
    }
  }

  Future<void> retry() => _checkNow();

  Future<void> _checkNow() async {
    if (kIsWeb) {
      try {
        // Penting: pakai base URL saat ini → tidak kena CORS
        final url = Uri.base.resolve('AssetManifest.json');
        final r = await http.get(url).timeout(const Duration(seconds: 3));
        isOnline.value = r.statusCode == 200;
      } catch (_) {
        isOnline.value = false;
      }
    } else {
      isOnline.value = await InternetConnection().hasInternetAccess;
    }
  }

  @override
  void onClose() {
    _sub?.cancel();
    _poll?.cancel();
    super.onClose();
  }
}
