import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'dart:io';

class FcmHelper {
  static const String _apiUrl =
      'https://acum-sobat-dev.azurewebsites.net/api/Points/notif_update_token';
  // static const String _apiUrl =
  // 'http://192.168.16.50:5106/api/Points/notif_update_token';

  /// Kirim token FCM ke backend SOBAT (hanya jika user sudah login)
  static Future<void> sendTokenToBackend() async {
    try {
      final sp = await SharedPreferences.getInstance();
      final platform = Platform.isAndroid
          ? 'Android'
          : Platform.isIOS
          ? 'iOS'
          : 'Unknown';
      // 🔹 Cek apakah user sudah login (punya ID_CUST)
      final idCustStr = sp.getString('ID_CUST');
      if (idCustStr == null || idCustStr.isEmpty) {
        debugPrint("⚠️ User belum login, token tidak dikirim.");
        return; // keluar diam-diam tanpa error
      }

      final customerId = int.tryParse(idCustStr);
      if (customerId == null || customerId == 0) {
        debugPrint("⚠️ ID_CUST tidak valid, token tidak dikirim.");
        return;
      }

      // 🔹 Ambil token dari Firebase
      final token = await FirebaseMessaging.instance.getToken();
      if (token == null || token.isEmpty) {
        debugPrint("⚠️ Token FCM kosong, tidak dikirim.");
        return;
      }

      // 🔹 Ambil USER_ID (optional)
      final userIdStr = sp.getString('USER_ID');
      final userId = int.tryParse(userIdStr ?? '') ?? customerId;

      // 🔹 Kirim token ke backend
      final body = jsonEncode({
        "customerId": customerId,
        "token": token,
        "userId": userId,
        "platform": platform, // 👈
      });

      final resp = await http.post(
        Uri.parse(_apiUrl),
        headers: {'Content-Type': 'application/json'},
        body: body,
      );

      if (resp.statusCode == 200) {
        debugPrint("✅ Token FCM dikirim ke backend (cust=$customerId)");
      } else {
        debugPrint(
          "❌ Gagal kirim token FCM (${resp.statusCode}): ${resp.body}",
        );
      }
    } catch (e) {
      debugPrint("⚠️ Error kirim token FCM: $e");
    }
  }
}
