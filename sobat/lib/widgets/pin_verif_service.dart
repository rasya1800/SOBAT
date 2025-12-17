import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:http/http.dart' as http;
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- atau: package:sobat/core/api_client.dart

class PinVerificationService extends GetxService {
  PinVerificationService({required this.apiBase});
  final String apiBase;
  final _api = ApiClient(); // <-- gunakan ApiClient

  /// Minta PIN via dialog standar (6 digit). Return null jika batal.
  Future<String?> promptPin({String title = 'Verifikasi PIN'}) async {
    final pinC = TextEditingController();
    final formKey = GlobalKey<FormState>();

    return await Get.dialog<String>(
      AlertDialog(
        title: Text(title),
        content: Form(
          key: formKey,
          child: TextFormField(
            controller: pinC,
            keyboardType: TextInputType.number,
            obscureText: true,
            decoration: const InputDecoration(
              hintText: 'Masukkan PIN (6 digit)',
            ),
            inputFormatters: [
              FilteringTextInputFormatter.digitsOnly,
              LengthLimitingTextInputFormatter(6),
            ],
            validator: (v) {
              if ((v ?? '').isEmpty) return 'PIN wajib diisi';
              if ((v ?? '').length != 6) return 'PIN harus 6 digit';
              return null;
            },
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Get.back(result: null),
            child: const Text('Batal'),
          ),
          ElevatedButton(
            onPressed: () {
              if (formKey.currentState?.validate() == true) {
                Get.back(result: pinC.text);
              }
            },
            child: const Text('Verifikasi'),
          ),
        ],
      ),
      barrierDismissible: false,
    );
  }

  /// Ambil ID_CUST dari SharedPreferences (fallback 0)
  Future<int> _getCustomerId() async {
    final sp = await SharedPreferences.getInstance();
    final idStr = sp.getString('ID_CUST');
    return int.tryParse(idStr ?? '') ?? 0;
  }

  /// Hit API /api/pin/verify. Return true jika PIN_OK.
  Future<bool> verifyPinWithBackend(String pin, {int? customerId}) async {
    try {
      final idCust = customerId ?? await _getCustomerId();
      if (idCust <= 0) {
        Get.snackbar('Gagal', 'ID customer tidak valid.');
        return false;
      }

      final body = {"iD_CUST": idCust, "pin": pin};
      final resp = await _api
          .post('/Points/pin/verify', body: body)
          .timeout(const Duration(seconds: 20));

      if (resp.statusCode != 200) {
        Get.snackbar('Gagal', 'Server ${resp.statusCode}');
        return false;
      }

      final map = jsonDecode(resp.body) as Map<String, dynamic>;
      final success = map['success'] == true;
      final code = (map['code'] ?? '').toString();
      final message = (map['message'] ?? '').toString();
      final data = (map['data'] as Map?) ?? {};
      final attemptsLeft = map['attemptsLeft']; // bisa null

      // ⬇️ Anggap sukses jika salah satu terpenuhi
      final isOk =
          success ||
          code.toUpperCase() == 'PIN_OK' ||
          message.toUpperCase() == 'OK';

      if (isOk) {
        // opsional: simpan no_hp
        final sp = await SharedPreferences.getInstance();
        final noHp = data['no_hp']?.toString();
        if (noHp != null && noHp.isNotEmpty) {
          await sp.setString('noHp', noHp);
        }

        // Get.snackbar(
        //   'PIN OK',
        //   'Verifikasi berhasil.',
        //   backgroundColor: Colors.green.shade50,
        //   colorText: Colors.green.shade900,
        // );
        return true;
      }

      // mapping error sederhana (tanpa PIN_LOCKED)
      String pretty = message.isEmpty ? 'Verifikasi PIN gagal.' : message;
      if (code == 'PIN_USER_NOT_FOUND') {
        pretty = 'Customer tidak ditemukan.';
      } else if (code == 'PIN_RECORD_NOT_FOUND') {
        pretty = 'Data PIN tidak ditemukan.';
      } else if (code == 'PIN_REQUIRED') {
        pretty = 'PIN wajib diisi.';
      }

      Get.snackbar(
        'Verifikasi gagal',
        pretty,
        backgroundColor: Colors.red.shade50,
        colorText: Colors.red.shade900,
      );
      return false;
    } catch (e) {
      Get.snackbar('Error', e.toString());
      return false;
    }
  }

  /// Flow lengkap: tampilkan dialog → verifikasi ke backend
  Future<bool> requestAndVerifyPin({int? customerId}) async {
    final pin = await promptPin();
    if (pin == null) return false; // batal
    return verifyPinWithBackend(pin, customerId: customerId);
  }
}
