import 'dart:async';
import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import 'package:pin_code_fields/pin_code_fields.dart';
import 'package:sobat/configs/app_routes.dart';
import '../../../constants/constant.dart';

class AuthForgotPinController extends GetxController {
  static const baseUrl = '${AppConstants.apiUrl}/Auth';

  // text controllers
  final phoneC = TextEditingController();
  final otpC = TextEditingController();
  final newPinC = TextEditingController();
  final confirmPinC = TextEditingController();

  // ui state
  final loading = false.obs;
  final isOtpVerified = false.obs;

  // focus & error anim untuk pin_code_fields
  final focusNewPin = FocusNode();
  final focusConfirmPin = FocusNode();
  final errorAnimOtp = StreamController<ErrorAnimationType>.broadcast();
  final errorAnimNewPin = StreamController<ErrorAnimationType>.broadcast();
  final errorAnimConfirmPin = StreamController<ErrorAnimationType>.broadcast();

  @override
  void onInit() {
    super.onInit();
    // auto-fill noHp dari arguments (kalau ada)
    final args = Get.arguments;
    final noHpArg = (args is Map && args['noHp'] != null) ? args['noHp'] : '';
    if (noHpArg is String && noHpArg.isNotEmpty) {
      phoneC.text = noHpArg;
    }
  }

  String _normalizePhone(String raw) {
    var p = raw.trim().replaceAll(RegExp(r'[^0-9]'), '');
    if (p.startsWith('62')) p = '0${p.substring(2)}';
    if (p.startsWith('062')) p = '0${p.substring(3)}';
    if (!p.startsWith('0')) p = '0$p';
    return p;
  }

  Future<bool> sendOtp() async {
    if (loading.value) return false;

    final noHp = _normalizePhone(phoneC.text);
    if (noHp.length < 10) {
      Get.snackbar(
        'Oops',
        'Nomor HP tidak valid',
        backgroundColor: Colors.white,
      );
      return false;
    }

    loading.value = true;
    try {
      final uri = Uri.parse('$baseUrl/auth_forgot_pin/request');
      final resp = await http.post(
        uri,
        headers: const {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
        body: jsonEncode({'noHp': noHp}),
      );

      // Amanin parse respons
      Map<String, dynamic> data;
      try {
        data = jsonDecode(resp.body) as Map<String, dynamic>;
      } catch (_) {
        data = {
          'success': resp.statusCode >= 200 && resp.statusCode < 300,
          'message': resp.body.isNotEmpty
              ? resp.body
              : 'Server tidak mengembalikan JSON',
        };
      }

      final success = data['success'] == true;
      final message =
          (data['message'] ?? (success ? 'OTP dikirim.' : 'Gagal mengirim OTP'))
              .toString();

      Get.snackbar(
        success ? 'Info' : 'Gagal',
        message,
        backgroundColor: Colors.white,
      );

      // DEV ONLY: selalu timpa field OTP kalau backend kirim otpDev
      if (data['otpDev'] != null) {
        otpC.text = data['otpDev'].toString(); // overwrite OTP lama
      }

      // Optional: behavior khusus
      final lowerMsg = message.toLowerCase();
      if (lowerMsg.contains('terblokir')) {
        // contoh: nonaktifkan tombol atau tampilkan dialog bantuan
        // isBlocked.value = true; // kalau kamu punya state ini
      } else if (lowerMsg.contains('tunggu sebentar')) {
        // contoh: mulai cooldown timer 30 detik (kalau kamu punya timer)
      }

      return success;
    } catch (e) {
      Get.snackbar(
        'Error',
        'Gagal Mengirimkan OTP Lupa PIN',
        backgroundColor: Colors.white,
      );
      return false;
    } finally {
      loading.value = false;
    }
  }

  // STEP 1: verifikasi OTP saja
  Future<void> verifyOtpOnly() async {
    if (loading.value) return;
    final noHp = _normalizePhone(phoneC.text);
    final otp = otpC.text.trim();

    if (otp.length != 6) {
      errorAnimOtp.add(ErrorAnimationType.shake);
      Get.snackbar('Oops', 'OTP harus 6 digit', backgroundColor: Colors.white);
      return;
    }

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_forgot_pin/verify'),
        headers: {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
        body: jsonEncode({'noHp': noHp, 'otp': otp}),
      );

      final data = jsonDecode(resp.body);
      if (data['success'] == true) {
        isOtpVerified.value = true; // => tampilkan form PIN
        await Future.delayed(const Duration(milliseconds: 50));
        focusNewPin.requestFocus();
        Get.snackbar(
          'Sukses',
          'OTP valid. Silakan buat PIN baru.',
          backgroundColor: Colors.white,
        );
      } else {
        errorAnimOtp.add(ErrorAnimationType.shake);
        Get.snackbar(
          'Gagal',
          (data['message'] ?? 'OTP salah').toString(),
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      errorAnimOtp.add(ErrorAnimationType.shake);
      Get.snackbar('Error', 'Gagal Verify OTP', backgroundColor: Colors.white);
    } finally {
      loading.value = false;
    }
  }

  // STEP 2: kirim PIN baru + konfirmasi (OTP sudah valid)
  Future<void> verifyAndResetPin() async {
    if (loading.value) return;
    if (!isOtpVerified.value) {
      Get.snackbar(
        'Oops',
        'Verifikasi OTP dulu.',
        backgroundColor: Colors.white,
      );
      return;
    }

    final noHp = _normalizePhone(phoneC.text);
    final otp = otpC.text.trim();
    final newPin = newPinC.text.trim();
    final confirmPin = confirmPinC.text.trim();

    if (newPin.length != 6) {
      errorAnimNewPin.add(ErrorAnimationType.shake);
      Get.snackbar(
        'Oops',
        'PIN baru harus 6 digit',
        backgroundColor: Colors.white,
      );
      return;
    }
    if (newPin != confirmPin) {
      errorAnimConfirmPin.add(ErrorAnimationType.shake);
      Get.snackbar(
        'Oops',
        'Konfirmasi PIN tidak cocok',
        backgroundColor: Colors.white,
      );
      return;
    }

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_forgot_pin/reset'),
        headers: {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
        body: jsonEncode({'noHp': noHp, 'otp': otp, 'newPin': newPin}),
      );

      final data = jsonDecode(resp.body);
      if (data['success'] == true) {
        Get.offAllNamed(AppRoutes.AUTH, arguments: {'noHp': noHp});
        Get.snackbar(
          'Sukses',
          (data['message'] ?? 'PIN berhasil direset').toString(),
          backgroundColor: Colors.white,
        );
        otpC.clear();
        newPinC.clear();
        confirmPinC.clear();
        // Get.offAllNamed(AppRoutes.AUTHLOGIN, arguments: {'noHp': noHp});
      } else {
        Get.snackbar(
          'Gagal',
          (data['message'] ?? 'Reset PIN gagal').toString(),
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      // Get.snackbar(
      //   'Error',
      //   'Gagal Verify Reset PIN',
      //   backgroundColor: Colors.white,
      // );
    } finally {
      loading.value = false;
    }
  }

  @override
  void onClose() {
    phoneC.dispose();
    otpC.dispose();
    newPinC.dispose();
    confirmPinC.dispose();
    focusNewPin.dispose();
    focusConfirmPin.dispose();
    errorAnimOtp.close();
    errorAnimNewPin.close();
    errorAnimConfirmPin.close();
    super.onClose();
  }
}
