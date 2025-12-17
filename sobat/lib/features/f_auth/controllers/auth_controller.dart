import 'package:get/get.dart';
import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'package:sobat/configs/app_routes.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:flutter/services.dart'; // ← untuk Clipboard
import '../../../constants/constant.dart';
import 'dart:async'; // untuk Completer
import 'package:sobat/services/fcm_helper.dart'; // paling atas file
import 'package:sobat/features/f_dashboard/controllers/dashboard_controller.dart';

class RegionItem {
  final String code;
  final String name;
  RegionItem({required this.code, required this.name});
  factory RegionItem.fromJson(Map<String, dynamic> json) =>
      RegionItem(code: json['code'], name: json['name']);
}

class AuthController extends GetxController {
  final pinC = TextEditingController();
  final phoneC = TextEditingController();
  final otpC = TextEditingController();
  final loading = false.obs;

  final phoneNumber = ''.obs;
  final otp = ''.obs;

  // ← NEW: status OTP valid (6 digit angka)
  final otpReady = false.obs;

  var provinsiList = <RegionItem>[].obs;
  var kotaList = <RegionItem>[].obs;
  var kecamatanList = <RegionItem>[].obs;
  var kelurahanList = <RegionItem>[].obs;
  var kodeposList = <String>[].obs;

  var selectedProvinsi = Rxn<RegionItem>();
  var selectedKota = Rxn<RegionItem>();
  var selectedKecamatan = Rxn<RegionItem>();
  var selectedKelurahan = Rxn<RegionItem>();
  var selectedKodePos = ''.obs;

  var isLoadingProvinsi = false.obs;
  var isLoadingKota = false.obs;
  var isLoadingKecamatan = false.obs;
  var isLoadingKelurahan = false.obs;
  var isLoadingKodepos = false.obs;

  // ===== Token storage helpers (SharedPreferences) =====
  static const _kAccess = 'accessToken';
  static const _kRefresh = 'refreshToken';
  static const _kAccessExpUtc = 'accessTokenExpUtc';

  // Optional: lock agar refresh hanya sekali saat banyak 401 barengan
  bool _refreshing = false;
  final List<Completer<bool>> _refreshWaiters = [];

  Future<void> _saveTokens({
    required String access,
    required String refresh,
    DateTime? accessExpUtc,
  }) async {
    final sp = await SharedPreferences.getInstance();
    await sp.setString(_kAccess, access);
    await sp.setString(_kRefresh, refresh);
    if (accessExpUtc != null) {
      await sp.setString(_kAccessExpUtc, accessExpUtc.toIso8601String());
    } else {
      await sp.remove(_kAccessExpUtc);
    }
  }

  /// Mengembalikan record (Dart 3): (access, refresh, expUtc)
  Future<(String?, String?, DateTime?)> _readTokens() async {
    final sp = await SharedPreferences.getInstance();
    final a = sp.getString(_kAccess);
    final r = sp.getString(_kRefresh);
    final expStr = sp.getString(_kAccessExpUtc);
    DateTime? exp;
    if (expStr != null) {
      try {
        exp = DateTime.parse(expStr).toUtc();
      } catch (_) {}
    }
    return (a, r, exp);
  }

  Future<void> _clearTokens() async {
    final sp = await SharedPreferences.getInstance();
    await sp.remove(_kAccess);
    await sp.remove(_kRefresh);
    await sp.remove(_kAccessExpUtc);
  }

  @override
  void onInit() {
    super.onInit();
    fetchProvinsi();

    clearOtpField(); // <— setiap buka halaman, OTP kosong
    // ← NEW: dengarkan perubahan OTP, update flag
    otpC.addListener(() {
      final code = otpC.text.trim();
      otpReady.value = RegExp(r'^\d{6}$').hasMatch(code);
    });
  }

  @override
  void onClose() {
    clearOtpField(); // <— setiap buka halaman, OTP kosong
    // dispose controller lain juga
    super.onClose();
  }

  @override
  void onReady() {
    super.onReady();
    clearOtpField(); // hanya sekali saat controller pertama kali ready
  }

  void clearOtpField() {
    otpC.clear();
    otpReady.value = false;
  }

  Future<bool> tryFillOtpFromClipboard() async {
    try {
      final data = await Clipboard.getData('text/plain');
      final raw = data?.text ?? '';
      final code = raw.replaceAll(RegExp(r'\D'), '');
      if (code.length == 6) {
        otpC.text = code; // listener akan update otpReady
        return true;
      }
    } catch (_) {}
    return false;
  }

  Future<void> fetchProvinsi() async {
    try {
      isLoadingProvinsi.value = true;
      final response = await http.get(
        Uri.parse("https://wilayah.id/api/provinces.json"),
      );
      if (response.statusCode == 200) {
        final data = json.decode(response.body)['data'] as List;
        provinsiList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        Get.snackbar(
          "Error",
          "Gagal memuat provinsi (${response.statusCode})",
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar(
        "Error",
        "Terjadi kesalahan saat memuat provinsi",
        backgroundColor: Colors.white,
      );
    } finally {
      isLoadingProvinsi.value = false;
    }
  }

  Future<void> fetchKota(String provinsiCode) async {
    try {
      isLoadingKota.value = true;
      final response = await http.get(
        Uri.parse("https://wilayah.id/api/regencies/$provinsiCode.json"),
      );
      if (response.statusCode == 200) {
        final data = json.decode(response.body)['data'] as List;
        kotaList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        Get.snackbar(
          "Error",
          "Gagal memuat kota/kabupaten (${response.statusCode})",
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar(
        "Error",
        "Terjadi kesalahan saat memuat kota/kabupaten",
        backgroundColor: Colors.white,
      );
    } finally {
      isLoadingKota.value = false;
    }
  }

  Future<void> fetchKecamatan(String kotaCode) async {
    try {
      isLoadingKecamatan.value = true;
      final response = await http.get(
        Uri.parse("https://wilayah.id/api/districts/$kotaCode.json"),
      );
      if (response.statusCode == 200) {
        final data = json.decode(response.body)['data'] as List;
        kecamatanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        Get.snackbar(
          "Error",
          "Gagal memuat kecamatan (${response.statusCode})",
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar(
        "Error",
        "Terjadi kesalahan saat memuat kecamatan",
        backgroundColor: Colors.white,
      );
    } finally {
      isLoadingKecamatan.value = false;
    }
  }

  Future<void> fetchKelurahan(String kecCode) async {
    try {
      isLoadingKelurahan.value = true;
      final response = await http.get(
        Uri.parse("https://wilayah.id/api/villages/$kecCode.json"),
      );
      if (response.statusCode == 200) {
        final data = json.decode(response.body)['data'] as List;
        kelurahanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        Get.snackbar(
          "Error",
          "Gagal memuat kelurahan (${response.statusCode})",
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar(
        "Error",
        "Terjadi kesalahan saat memuat kelurahan",
        backgroundColor: Colors.white,
      );
    } finally {
      isLoadingKelurahan.value = false;
    }
  }

  Future<void> fetchKodeposByKelurahan(String kelurahanName) async {
    try {
      isLoadingKodepos.value = true;
      final url = Uri.parse(
        "https://kodepos.vercel.app/search?q=$kelurahanName",
      );
      final response = await http.get(url);
      if (response.statusCode == 200) {
        final decoded = json.decode(response.body);
        final data = decoded['data'] as List;
        final List<String> result = data
            .map((e) => e['code'].toString())
            .toSet()
            .toList();
        kodeposList.value = result;
        selectedKodePos.value = result.isNotEmpty ? result.first : '';
      } else {
        Get.snackbar(
          "Error",
          "Gagal mengambil data kode pos (${response.statusCode})",
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar(
        "Error",
        "Terjadi kesalahan saat mengambil kode pos",
        backgroundColor: Colors.white,
      );
    } finally {
      isLoadingKodepos.value = false;
    }
  }

  static const baseUrl = '${AppConstants.apiUrl}/Auth';

  String _normalizePhone(String raw) {
    var p = raw.trim();
    p = p.replaceAll(RegExp(r'[^0-9]'), '');
    if (p.startsWith('62')) p = '0${p.substring(2)}';
    if (p.startsWith('062')) p = '0${p.substring(3)}';
    if (!p.startsWith('0')) p = '0$p';
    return p;
  }

  Future<void> sendOtp() async {
    final noHp = _normalizePhone(phoneC.text);
    if (noHp.length < 10) {
      Get.snackbar(
        'Oops',
        'Nomor HP tidak valid',
        backgroundColor: Colors.white,
      );
      return;
    }

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_sent_otp'),
        headers: {'Content-Type': 'application/json'},
        body: jsonEncode({'noHp': noHp}),
      );
      final data = jsonDecode(resp.body);

      Get.snackbar(
        'Info',
        data['message']?.toString() ?? 'Berhasil',
        backgroundColor: Colors.white,
      );

      // if (data['otpDev'] != null) {
      //   otpC.text = data['otpDev'].toString();
      // }

      final msg = (data['message'] ?? '').toString().toLowerCase();
      if (msg.contains('silakan login')) {
        clearOtpField(); // <— kosongkan sebelum pindah
        Get.toNamed(AppRoutes.AUTHLOGIN, arguments: {'noHp': noHp});
      } else if (msg.contains('registrasi') || msg.contains('daftar')) {
        clearOtpField(); // <— kosongkan sebelum pindah
        Get.toNamed(AppRoutes.AUTH, arguments: {'noHp': noHp});
      }
    } catch (e) {
      Get.snackbar(
        'Error',
        'Gagal kirim sent OTP',
        backgroundColor: Colors.white,
      );
    } finally {
      loading.value = false;
    }
  }

  Future<void> verifyOtp() async {
    final noHp = _normalizePhone(phoneC.text);
    final otp = otpC.text.trim();
    if (otp.isEmpty) {
      Get.snackbar('Oops', 'OTP wajib diisi', backgroundColor: Colors.white);
      return;
    }

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_verify_otp'),
        headers: {'Content-Type': 'application/json'},
        body: jsonEncode({'noHp': noHp, 'otp': otp}),
      );
      final data = jsonDecode(resp.body);

      if (data['success'] == true) {
        Get.snackbar(
          'Sukses',
          'OTP valid. Lanjut registrasi.',
          backgroundColor: Colors.white,
        );
        otpC.clear();
        Get.toNamed(AppRoutes.AUTHREGISTER, arguments: {'noHp': noHp});
      } else {
        Get.snackbar(
          'Gagal',
          data['message']?.toString() ?? 'OTP salah',
          backgroundColor: Colors.white,
        );
      }
    } catch (e) {
      Get.snackbar('Error', 'Gagal Verify OTP', backgroundColor: Colors.white);
    } finally {
      loading.value = false;
    }
  }

  // helper key case-insensitive (biar aman baca ID_CUST)
  T? _pickCI<T>(Map m, String key) {
    final match = m.keys.cast<String?>().firstWhere(
      (k) => k != null && k.toLowerCase() == key.toLowerCase(),
      orElse: () => null,
    );
    return match == null ? null : m[match] as T?;
  }

  Future<bool> login() async {
    if (loading.value) return false;

    final noHp = _normalizePhone(phoneC.text);
    final pin = pinC.text.trim();

    if (noHp.length < 10) {
      Get.snackbar(
        'Oops',
        'Nomor HP tidak valid',
        backgroundColor: Colors.white,
      );
      return false;
    }
    if (pin.length != 6) {
      Get.snackbar('Oops', 'PIN harus 6 digit', backgroundColor: Colors.white);
      return false;
    }

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_login'),
        headers: const {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
        body: jsonEncode({'noHp': noHp, 'pin': pin}),
      );

      final Map<String, dynamic> data = jsonDecode(resp.body);
      final success = data['success'] == true;
      final message = (data['message'] ?? '').toString();
      if (!success) {
        Get.snackbar(
          'Login Gagal',
          message.isNotEmpty ? message : 'Tidak dapat terhubung ke Server',
          backgroundColor: Colors.white,
        );
        return false;
      }

      // === SIMPAN TOKEN DARI RESPONSE ===
      final Map<String, dynamic>? tokenObj =
          data['token'] as Map<String, dynamic>?;
      final String? accessToken = tokenObj?['accessToken']?.toString();
      final String? expiresAtStr = tokenObj?['expiresAtUtc']?.toString();
      final String? refreshToken = data['refreshToken']?.toString();

      DateTime? accessExpUtc;
      if (expiresAtStr != null) {
        try {
          accessExpUtc = DateTime.parse(expiresAtStr).toUtc();
        } catch (_) {}
      }

      if (accessToken != null && refreshToken != null) {
        await _saveTokens(
          access: accessToken,
          refresh: refreshToken,
          accessExpUtc: accessExpUtc,
        );
      }

      // === Ambil datacustomer (ID_CUST case-insensitive) ===
      final Map<String, dynamic> dc =
          (data['datacustomer'] ?? {}) as Map<String, dynamic>;

      int? idCust;
      final rawId = _pickCI<Object?>(dc, 'ID_CUST');
      if (rawId is int) {
        idCust = rawId;
      } else if (rawId is String) {
        idCust = int.tryParse(rawId);
      }

      // === Normalisasi profile dengan helper lower-case ===
      Map<String, dynamic>? profile = _normalizeProfileCI(dc['profile']);

      // Simpan session ringan (punya kamu)
      final sp = await SharedPreferences.getInstance();
      await sp.setString('noHp', noHp);
      if (idCust != null) {
        await sp.setString('ID_CUST', idCust.toString());
      } else {
        await sp.remove('ID_CUST');
      }
      if (profile != null) {
        await sp.setString('profile_json', jsonEncode(profile));
      } else {
        await sp.remove('profile_json');
      }
      await sp.setString('lastLoginAt', DateTime.now().toIso8601String());

      // ✅ Kirim token FCM setelah login sukses
      await Future.delayed(
        const Duration(milliseconds: 300),
      ); // beri waktu flush
      // ✅ Kirim token FCM setelah login sukses
      await sp.setString('ID_CUST', idCust.toString());
      await FcmHelper.sendTokenToBackend(); // hanya jalan kalau ada ID_CUST

      // ✅ Update DashboardController (jika sudah ada instance-nya)
      if (Get.isRegistered<DashboardController>()) {
        await Get.find<DashboardController>().refreshafterlogin();
      }

      // Arahkan ke dashboard
      Get.offAllNamed(
        AppRoutes.DASHBOARD,
        arguments: {'ID_CUST': idCust, 'noHp': noHp, 'profile': profile},
      );

      return true;
    } catch (e) {
      Get.snackbar('Error', 'Maaf Gagal Login', backgroundColor: Colors.white);
      return false;
    } finally {
      loading.value = false;
    }
  }

  Map<String, dynamic>? _normalizeProfileCI(dynamic profileRaw) {
    if (profileRaw is! Map) return null;

    // lower-case semua key
    final lower = <String, dynamic>{};
    profileRaw.forEach((k, v) {
      if (k != null) lower[k.toString().toLowerCase()] = v;
    });

    // mapping akhir yang rapi (opsional: ubah ke format yang kamu mau)
    return {
      'nama': lower['nama'],
      'email': lower['email'],
      'profesi': lower['profesi'],
      'jenis_kelamin': lower['jenis_kelamin'],
      'tempat_lahir': lower['tempat_lahir'],
      'tanggal_lahir': lower['tanggal_lahir'],
      'alamat_domisili': lower['alamat_domisili'],
      'provinsi': lower['provinsi'],
      'kota': lower['kota'],
      'kecamatan': lower['kecamatan'],
      'kelurahan': lower['kelurahan'],
      'kode_pos': lower['kode_pos'] ?? lower['kodepos'],
    };
  }
}
