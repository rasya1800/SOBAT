// lib/features/f_auth/controllers/auth_register_controller.dart
import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import '/configs/app_routes.dart';
import '../../../constants/constant.dart';

/// Model wilayah (kalau sudah punya file model sendiri, silakan pindah ke sana)
class RegionItem {
  final String code;
  final String name;
  RegionItem({required this.code, required this.name});
  factory RegionItem.fromJson(Map<String, dynamic> json) =>
      RegionItem(code: json['code'], name: json['name']);
}

/// Controller KHUSUS halaman REGISTER
class AuthRegisterController extends GetxController {
  // ===== Form controllers =====
  final phoneC = TextEditingController();
  final pinC = TextEditingController();
  final confirmPinC = TextEditingController();
  final firstNameC = TextEditingController();
  final lastNameC = TextEditingController();
  final emailC = TextEditingController();
  final tempatLahirC = TextEditingController();
  final tanggalLahirC = TextEditingController(); // display only
  final alamatC = TextEditingController();

  DateTime? tanggalLahir; // yang dikirim ke API (ISO)

  // confirm pin
  final pinErr = RxnString(); // pesan error PIN
  final confirmErr = RxnString(); // pesan error konfirmasi
  final pinMatch = false.obs; // true kalau cocok
  final canSubmit = false.obs; // untuk enable tombol

  // ===== Dropdown simple =====
  final profesi = ''.obs; // "Pekerja Bangunan" / "User" / "Toko"
  final jenisKelamin = ''.obs; // "Laki-laki" / "Perempuan"

  // ===== Wilayah =====
  final provinsiList = <RegionItem>[].obs;
  final kotaList = <RegionItem>[].obs;
  final kecamatanList = <RegionItem>[].obs;
  final kelurahanList = <RegionItem>[].obs;
  final kodeposList = <String>[].obs;

  final selectedProvinsi = Rxn<RegionItem>();
  final selectedKota = Rxn<RegionItem>();
  final selectedKecamatan = Rxn<RegionItem>();
  final selectedKelurahan = Rxn<RegionItem>();
  final selectedKodePos = ''.obs;

  final isLoadingProvinsi = false.obs;
  final isLoadingKota = false.obs;
  final isLoadingKecamatan = false.obs;
  final isLoadingKelurahan = false.obs;
  final isLoadingKodepos = false.obs;

  // state
  final loading = false.obs;

  /// base URL backend kamu (sama seperti di AuthController lama)
  static const baseUrl = '${AppConstants.apiUrl}/Auth';

  @override
  void onInit() {
    super.onInit();
    pinC.addListener(() => onPinChanged(pinC.text));
    confirmPinC.addListener(() => onConfirmChanged(confirmPinC.text));
    // Prefill noHp dari arguments (opsional)
    final args = (Get.arguments is Map)
        ? Get.arguments as Map
        : <String, dynamic>{};
    final preHp = (args['noHp'] ?? '').toString();
    if (preHp.isNotEmpty) phoneC.text = preHp;

    fetchProvinsi();
  }

  void onPinChanged(String v) {
    if (v.isEmpty) {
      pinErr.value = 'PIN wajib diisi';
    } else if (v.length != 6) {
      pinErr.value = 'PIN harus 6 digit';
    } else if (!RegExp(r'^\d{6}$').hasMatch(v)) {
      pinErr.value = 'PIN hanya angka';
    } else {
      pinErr.value = null;
    }
    _recalc();
  }

  void onConfirmChanged(String v) {
    if (v.isEmpty) {
      confirmErr.value = 'Konfirmasi PIN wajib diisi';
    } else if (v.length != 6) {
      confirmErr.value = 'PIN harus 6 digit';
    } else if (v != pinC.text) {
      confirmErr.value = 'PIN tidak sama';
    } else {
      confirmErr.value = null;
    }
    _recalc();
  }

  void _recalc() {
    pinMatch.value =
        pinErr.value == null &&
        confirmErr.value == null &&
        confirmPinC.text == pinC.text &&
        pinC.text.length == 6;

    // contoh: tombol aktif kalau semua field wajib valid + pinMatch
    canSubmit.value = pinMatch.value; // tambahkan syarat lain jika perlu
  }

  @override
  void onClose() {
    phoneC.dispose();
    pinC.dispose();
    confirmPinC.dispose();
    firstNameC.dispose();
    lastNameC.dispose();
    emailC.dispose();
    tempatLahirC.dispose();
    tanggalLahirC.dispose();
    alamatC.dispose();
    super.onClose();
  }

  // ===== Helpers =====
  void setTanggalLahir(DateTime d) {
    tanggalLahir = d;
    tanggalLahirC.text =
        '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
  }

  String _normalizePhone(String raw) {
    var p = raw.trim().replaceAll(RegExp(r'[^0-9]'), '');
    if (p.startsWith('62')) p = '0${p.substring(2)}';
    if (p.startsWith('062')) p = '0${p.substring(3)}';
    if (!p.startsWith('0')) p = '0$p';
    return p;
  }

  void _toast(String t, String m) =>
      Get.snackbar(t, m, backgroundColor: Colors.white);

  // ======= API wilayah =======
  Future<void> fetchProvinsi() async {
    try {
      isLoadingProvinsi.value = true;
      final r = await http.get(
        Uri.parse('https://wilayah.id/api/provinces.json'),
      );
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        provinsiList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat provinsi (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat memuat provinsi: $e');
    } finally {
      isLoadingProvinsi.value = false;
    }
  }

  Future<void> fetchKota(String provCode) async {
    try {
      isLoadingKota.value = true;
      final r = await http.get(
        Uri.parse('https://wilayah.id/api/regencies/$provCode.json'),
      );
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kotaList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kota/kab (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat memuat kota/kab: $e');
    } finally {
      isLoadingKota.value = false;
    }
  }

  Future<void> fetchKecamatan(String kotaCode) async {
    try {
      isLoadingKecamatan.value = true;
      final r = await http.get(
        Uri.parse('https://wilayah.id/api/districts/$kotaCode.json'),
      );
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kecamatanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kecamatan (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat memuat kecamatan: $e');
    } finally {
      isLoadingKecamatan.value = false;
    }
  }

  Future<void> fetchKelurahan(String kecCode) async {
    try {
      isLoadingKelurahan.value = true;
      final r = await http.get(
        Uri.parse('https://wilayah.id/api/villages/$kecCode.json'),
      );
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kelurahanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kelurahan (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat memuat kelurahan: $e');
    } finally {
      isLoadingKelurahan.value = false;
    }
  }

  Future<void> fetchKodeposByKelurahan(String kelurahanLowerCase) async {
    try {
      isLoadingKodepos.value = true;
      final url = Uri.parse(
        'https://kodepos.vercel.app/search?q=$kelurahanLowerCase',
      );
      final r = await http.get(url);
      if (r.statusCode == 200) {
        final decoded = json.decode(r.body);
        final data = decoded['data'] as List;
        final result = data
            .map((e) => e['code'].toString())
            .toSet()
            .toList(); // unikkan
        kodeposList.value = result;
        selectedKodePos.value = result.isNotEmpty ? result.first : '';
      } else {
        _toast('Error', 'Gagal ambil kode pos (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat ambil kode pos: $e');
    } finally {
      isLoadingKodepos.value = false;
    }
  }

  // ======= REGISTER =======
  Future<bool> register() async {
    if (loading.value) return false;

    final noHp = _normalizePhone(phoneC.text);
    final pin = pinC.text.replaceAll(RegExp(r'[^0-9]'), '');
    final nama = '${firstNameC.text.trim()} ${lastNameC.text.trim()}'.trim();

    // validasi minimal
    if (noHp.length < 10) {
      _toast('Oops', 'Nomor HP tidak valid');
      return false;
    }
    if (pin.length != 6) {
      _toast('Oops', 'PIN harus 6 digit');
      return false;
    }
    if (nama.isEmpty) {
      _toast('Oops', 'Nama wajib diisi');
      return false;
    }
    if (alamatC.text.trim().isEmpty) {
      _toast('Oops', 'Alamat wajib diisi');
      return false;
    }
    if (selectedProvinsi.value == null ||
        selectedKota.value == null ||
        selectedKecamatan.value == null ||
        selectedKelurahan.value == null ||
        selectedKodePos.value.isEmpty) {
      _toast('Oops', 'Provinsi/Kota/Kecamatan/Kelurahan/Kode Pos wajib diisi');
      return false;
    }

    final body = {
      "noHp": noHp,
      "pin": pin,
      "nama": nama,
      "email": _nn(emailC.text),
      "profesi": _nn(profesi.value),
      "jenisKelamin": _nn(jenisKelamin.value),
      "tempatLahir": _nn(tempatLahirC.text),
      "tanggalLahir": tanggalLahir?.toIso8601String(),
      "alamat": _nn(alamatC.text),
      "provinsi": selectedProvinsi.value?.name,
      "kota": selectedKota.value?.name,
      "kecamatan": selectedKecamatan.value?.name,
      "kelurahan": selectedKelurahan.value?.name,
      "kodePos": selectedKodePos.value,
    };

    loading.value = true;
    try {
      final resp = await http.post(
        Uri.parse('$baseUrl/auth_register'),
        headers: const {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
        body: jsonEncode(body),
      );

      Map<String, dynamic> data = {};
      try {
        data = jsonDecode(resp.body) as Map<String, dynamic>;
      } catch (_) {}
      final success = (resp.statusCode == 200) && (data['success'] == true);
      final msg =
          (data['message'] ??
                  (success ? 'Registrasi berhasil' : 'Registrasi gagal'))
              .toString();

      _toast(success ? 'Info' : 'Gagal', msg);
      if (!success) return false;

      // sukses → ke login, prefill noHp
      Get.offAllNamed(AppRoutes.AUTHLOGIN, arguments: {'noHp': noHp});
      return true;
    } catch (e) {
      _toast('Error', e.toString());
      return false;
    } finally {
      loading.value = false;
    }
  }

  String? _nn(String? s) {
    final v = (s ?? '').trim();
    return v.isEmpty ? null : v;
  }
}
