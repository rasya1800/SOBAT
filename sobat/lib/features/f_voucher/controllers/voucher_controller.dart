// File: lib/features/f_voucher/controllers/voucher_controller.dart
import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:image_picker/image_picker.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../../f_dashboard/controllers/dashboard_controller.dart';
import 'package:sobat/configs/app_routes.dart';
import 'package:sobat/services/api_client.dart'; // <-- pakai ApiClient
import '../../../constants/constant.dart';

class VoucherController extends GetxController {
  // ====== STATE ======
  final voucher = Rxn<dynamic>(); // placeholder model kalau dibutuhkan
  final scannedData = ''.obs;
  final isProcessing = false.obs;
  final ImagePicker _picker = ImagePicker();
  RxInt currentIndex = 0.obs;

  // Api client (auto Authorization + auto refresh + retry 401/403)
  final _api = ApiClient();

  void changeTab(int index) => currentIndex.value = index;

  Future<bool> onDetect(String code) async {
    if (code.isEmpty || isProcessing.value) return false;
    scannedData.value = code;
    return _redeem(code); // balikin hasil ke screen
  }

  Future<bool> _redeem(String code) async {
    if (isProcessing.value) return false;
    isProcessing.value = true;
    try {
      final sp = await SharedPreferences.getInstance();
      final idCust = int.tryParse(sp.getString('ID_CUST') ?? '');
      if (idCust == null || idCust <= 0) {
        Get.snackbar('Gagal', 'Silakan login terlebih dahulu.');
        return false;
      }

      // === ganti ke ApiClient (relative path ke base api) ===
      final resp = await _api.post(
        '/Voucher/redeem',
        body: {'code': code, 'customerId': idCust},
      );

      final data = jsonDecode(resp.body);
      final success = data['success'] == true;
      final msg = (data['message'] ?? '').toString();

      if (success) {
        Get.snackbar(
          'Sukses',
          msg.isEmpty ? 'Redeem berhasil' : msg,
          snackPosition: SnackPosition.TOP,
          backgroundColor: Colors.green.shade50,
          colorText: Colors.green.shade900,
          titleText: Text(
            'Sukses',
            style: TextStyle(
              color: Colors.green.shade800,
              fontWeight: FontWeight.w700,
            ),
          ),
          messageText: Text(
            msg.isEmpty ? 'Redeem berhasil' : msg,
            style: TextStyle(color: Colors.green.shade900),
          ),
          icon: const Icon(Icons.check_circle, color: Colors.green),
          leftBarIndicatorColor: Colors.green,
          margin: const EdgeInsets.all(12),
          borderRadius: 12,
          snackStyle: SnackStyle.FLOATING,
          duration: const Duration(seconds: 2),
        );
      } else {
        Get.snackbar(
          'Gagal',
          msg.isEmpty ? 'Redeem gagal' : msg,
          snackPosition: SnackPosition.TOP,
          backgroundColor: Colors.white,
          colorText: Colors.black87,
          titleText: const Text(
            'Gagal',
            style: TextStyle(color: Colors.red, fontWeight: FontWeight.w700),
          ),
          messageText: Text(
            msg.isEmpty ? 'Redeem gagal' : msg,
            style: const TextStyle(color: Colors.black87),
          ),
          icon: const Icon(Icons.error_outline, color: Colors.red),
          leftBarIndicatorColor: Colors.red,
          borderColor: Colors.redAccent.shade100,
          borderWidth: 1,
          margin: const EdgeInsets.all(12),
          borderRadius: 12,
          snackStyle: SnackStyle.FLOATING,
          duration: const Duration(seconds: 2),
        );
      }

      if (success) {
        // pindah ke dashboard & refresh poin
        Get.offAllNamed(AppRoutes.DASHBOARD);
        await Future.delayed(const Duration(milliseconds: 300));
        if (Get.isRegistered<DashboardController>()) {
          await Get.find<DashboardController>().refreshPoint();
        }
      }

      return success;
    } catch (e) {
      Get.snackbar('Error', e.toString());
      return false;
    } finally {
      await Future.delayed(const Duration(milliseconds: 300));
      isProcessing.value = false;
    }
  }

  Future<bool> manualRedeem(String code) async => _redeem(code);

  // Upload gambar dan coba baca QR dari gambar menggunakan MobileScanner
  Future<void> onUpload(MobileScannerController camera) async {
    try {
      final XFile? image = await _picker.pickImage(source: ImageSource.gallery);
      if (image == null) {
        Get.snackbar("Info", "Tidak ada gambar dipilih");
        return;
      }
      // mobile_scanner mendukung analisa gambar
      await camera.analyzeImage(image.path);
      // hasilnya akan memicu onDetect() via callback di screen
    } catch (e) {
      Get.snackbar("Error", "Gagal membaca gambar: $e");
    }
  }
}
