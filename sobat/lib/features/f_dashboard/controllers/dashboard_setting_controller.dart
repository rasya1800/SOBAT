import 'dart:convert';
import 'package:get/get.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '/configs/app_routes.dart';
import '/features/f_dashboard/controllers/dashboard_controller.dart';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;

import '/constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- pakai ApiClient

class DashboardSettingController extends GetxController {
  final _api = ApiClient(); // <-- client dengan auto auth/refresh

  final nama = ''.obs;
  final noHp = ''.obs;
  final pinVerifying = false.obs;
  final pinError = RxnString();

  @override
  void onInit() {
    super.onInit();
    _loadProfile();
  }

  Future<void> _loadProfile() async {
    final sp = await SharedPreferences.getInstance();
    noHp.value = sp.getString('noHp') ?? '';
    final s = sp.getString('profile_json');
    if (s != null && s.isNotEmpty) {
      try {
        final map = jsonDecode(s) as Map<String, dynamic>;
        nama.value = (map['nama'] ?? map['NAMA'] ?? '').toString();
      } catch (_) {}
    }
  }

  String get initials {
    final n = nama.value.trim();
    if (n.isEmpty) return '??';
    final parts = n.split(RegExp(r'\s+'));
    if (parts.length == 1) return parts.first.substring(0, 1).toUpperCase();
    return (parts[0].substring(0, 1) + parts[1].substring(0, 1)).toUpperCase();
  }

  String get maskedPhone {
    final p = noHp.value.replaceAll(RegExp(r'[^0-9]'), '');
    if (p.length <= 6) return '+62 $p';
    final head = p.substring(0, 8);
    return '+62 ${head.replaceFirst(RegExp(r'^0'), '')} **** ****';
  }

  // === actions ===
  void goEditProfile() {
    Get.snackbar(
      'Info',
      'Menu Ubah Profil coming soon',
      backgroundColor: Colors.white,
    );
  }

  void openTerms() {
    Get.snackbar(
      'Syarat & Ketentuan',
      'Tampilkan halaman S&K / webview.',
      backgroundColor: Colors.white,
    );
  }

  void openPrivacy() {
    Get.snackbar(
      'Kebijakan Privasi',
      'Tampilkan halaman Privasi / webview.',
      backgroundColor: Colors.white,
    );
  }

  void openFAQ() {
    Get.snackbar(
      'Pertanyaan Umum',
      'Tampilkan FAQ.',
      backgroundColor: Colors.white,
    );
  }

  void openAbout() {
    Get.snackbar(
      'Tentang Kami',
      'Tampilkan About.',
      backgroundColor: Colors.white,
    );
  }

  Future<void> logout() async {
    // Jika sudah ada handler di DashboardController
    if (Get.isRegistered<DashboardController>()) {
      await Get.find<DashboardController>().logout();
      return;
    }

    // Keys token (samakan dengan login/refresh)
    const kAccess = 'accessToken';
    const kRefresh = 'refreshToken';
    const kAccessExpUtc = 'accessTokenExpUtc';

    final sp = await SharedPreferences.getInstance();
    final refresh = sp.getString(kRefresh);

    try {
      // Revoke refresh token TANPA Authorization header
      if (refresh != null && refresh.isNotEmpty) {
        final uri = Uri.parse('${AppConstants.apiUrl}/Auth/auth_logout');
        await http.post(
          uri,
          headers: const {
            'Content-Type': 'application/json',
            'Accept': 'application/json',
          },
          body: jsonEncode({'refreshToken': refresh}),
        );
      }
    } catch (_) {
      // boleh diabaikan; tetap lanjut bersihkan sesi lokal
    } finally {
      await sp.remove('noHp');
      await sp.remove('ID_CUST');
      await sp.remove('profile');
      await sp.remove('profile_json');
      await sp.remove('lastLoginAt');
      await sp.remove(kAccess);
      await sp.remove(kRefresh);
      await sp.remove(kAccessExpUtc);

      Get.offAllNamed(AppRoutes.AUTH);
    }
  }

  Future<void> openProfileWithPin() async {
    final pinC = TextEditingController();
    final formKey = GlobalKey<FormState>();
    pinError.value = null;

    await Get.dialog(
      WillPopScope(
        onWillPop: () async => !pinVerifying.value,
        child: Obx(
          () => AlertDialog(
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(16),
            ),
            title: const Text('Verifikasi PIN'),
            content: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  TextFormField(
                    controller: pinC,
                    autofocus: true,
                    maxLength: 6,
                    obscureText: true,
                    keyboardType: TextInputType.number,
                    decoration: InputDecoration(
                      labelText: 'Masukkan PIN (6 digit)',
                      errorText: pinError.value,
                      counterText: '',
                    ),
                    validator: (v) {
                      if (v == null || v.trim().isEmpty)
                        return 'PIN wajib diisi';
                      if (v.length != 6) return 'PIN harus 6 digit';
                      if (!RegExp(r'^\d{6}$').hasMatch(v))
                        return 'Hanya angka 0-9';
                      return null;
                    },
                    onFieldSubmitted: (_) => _submitPin(pinC, formKey),
                  ),
                  const SizedBox(height: 8),
                  if (pinVerifying.value)
                    const Row(
                      children: [
                        SizedBox(
                          width: 16,
                          height: 16,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        ),
                        SizedBox(width: 8),
                        Text('Memverifikasi…'),
                      ],
                    ),
                ],
              ),
            ),
            actions: [
              TextButton(
                onPressed: pinVerifying.value ? null : () => Get.back(),
                child: const Text('Batal'),
              ),
              FilledButton(
                onPressed: pinVerifying.value
                    ? null
                    : () => _submitPin(pinC, formKey),
                child: const Text('Lanjut'),
              ),
            ],
          ),
        ),
      ),
      barrierDismissible: !pinVerifying.value,
    );
  }

  void _submitPin(
    TextEditingController pinC,
    GlobalKey<FormState> formKey,
  ) async {
    if (!(formKey.currentState?.validate() ?? false)) return;

    pinError.value = null;
    pinVerifying.value = true;

    try {
      final ok = await _verifyPin(pinC.text.trim());
      if (ok) {
        Get.back(); // tutup dialog
        Get.toNamed(AppRoutes.PROFILE);
      } else {
        pinError.value = 'PIN salah';
      }
    } catch (e) {
      pinError.value = e.toString();
    } finally {
      pinVerifying.value = false;
    }
  }

  // ===== Verifikasi PIN via ApiClient (auto-Bearer + refresh) =====
  Future<bool> _verifyPin(String pin) async {
    final idCust = await _getIdFromSP() ?? 0; // schema minta angka, fallback 0

    final resp = await _api.post(
      '/Points/pin/verify',
      body: {
        'iD_CUST': idCust, // <-- per schema (case sensitive)
        'pin': pin,
      },
    );

    if (resp.statusCode != 200) {
      throw 'Server ${resp.statusCode}';
    }

    final Map<String, dynamic> map = jsonDecode(resp.body);
    // asumsi backend: { success: bool, message?: string }
    return map['success'] == true;
  }

  Future<int?> _getIdFromSP() async {
    final sp = await SharedPreferences.getInstance();
    final s = sp.getString('ID_CUST');
    return (s != null) ? int.tryParse(s) : null;
  }
}
