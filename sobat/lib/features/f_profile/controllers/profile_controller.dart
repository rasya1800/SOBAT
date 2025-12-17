import 'dart:convert';
import 'package:collection/collection.dart'; // for firstWhereOrNull
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:http/http.dart' as http;
import 'package:sobat/configs/app_routes.dart';

import '../../../constants/constant.dart';
import '../models/profile_model.dart';
import '../models/profile_region_model.dart';
import 'package:sobat/services/api_client.dart'; // <-- ApiClient (sesuaikan path)

class ProfileController extends GetxController {
  // --- deps ---
  final _api = ApiClient(); // <-- hanya untuk base API (internal)

  // --- state umum ---
  final isLoading = true.obs;
  final saving = false.obs;
  final error = RxnString();
  final profile = Rxn<ProfileModel>();

  // --- form controllers ---
  final namaC = TextEditingController();
  final profesiC = TextEditingController();
  final emailC = TextEditingController();
  final jenisKelaminC = RxnString(); // "Laki-laki" / "Perempuan"
  final tempatLahirC = TextEditingController();
  final tanggalLahirC = Rxn<DateTime>();

  final alamatC = TextEditingController();
  final provinsiC = TextEditingController();
  final kotaC = TextEditingController();
  final kecamatanC = TextEditingController();
  final kelurahanC = TextEditingController();
  final kodePosC = TextEditingController();

  int? _idCust;

  // --- Wilayah (lists & selections) ---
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

  // target nama dari API profil (untuk sequencer)
  String? _targetProvName, _targetKotaName, _targetKecName, _targetKelName;

  // request-token untuk cegah race condition pada fetch berantai
  String? _lastProvReq, _lastKotaReq, _lastKecReq, _lastKelReq;

  @override
  void onInit() {
    super.onInit();
    _resolveIdThenLoad();
  }

  Future<void> _resolveIdThenLoad() async {
    try {
      isLoading.value = true;
      error.value = null;

      // ambil ID_CUST dari arguments atau SharedPreferences
      final args = Get.arguments;
      if (args is Map && args['ID_CUST'] != null) {
        _idCust = (args['ID_CUST'] is int)
            ? args['ID_CUST'] as int
            : int.tryParse(args['ID_CUST'].toString());
      }
      _idCust ??= await _getIdFromSP();

      if (_idCust == null || _idCust! <= 0) {
        error.value = 'ID customer tidak ditemukan.';
        return;
      }

      await fetchProfile(_idCust!);
    } catch (e) {
      error.value = e.toString();
    } finally {
      isLoading.value = false;
    }
  }

  Future<int?> _getIdFromSP() async {
    final sp = await SharedPreferences.getInstance();
    final s = sp.getString('ID_CUST');
    return (s != null) ? int.tryParse(s) : null;
  }

  // --- API Profile (BASE URL / internal) ---
  Future<void> fetchProfile(int id) async {
    final resp = await _api.get('/Profile/$id'); // <-- ganti ke ApiClient

    if (resp.statusCode != 200) {
      error.value = 'Server ${resp.statusCode}';
      return;
    }

    final map = jsonDecode(resp.body) as Map<String, dynamic>;
    if (map['success'] != true || map['data'] == null) {
      error.value = map['message']?.toString() ?? 'Gagal memuat profil';
      return;
    }

    final m = ProfileModel.fromJson(map['data'] as Map<String, dynamic>);
    profile.value = m;
    _fillForm(m);

    // simpan target nama dari API (untuk auto-hydrate)
    _targetProvName = m.provinsi;
    _targetKotaName = m.kota;
    _targetKecName = m.kecamatan;
    _targetKelName = m.kelurahan;

    // sequencer: isi dropdown & text otomatis dari nama
    await hydrateFromProfileNames();
  }

  // --- Sequencer: nama ➜ isi list ➜ set selection berantai ---
  Future<void> hydrateFromProfileNames() async {
    final pName = (_targetProvName ?? provinsiC.text).trim();
    final kName = (_targetKotaName ?? kotaC.text).trim();
    final kcName = (_targetKecName ?? kecamatanC.text).trim();
    final klName = (_targetKelName ?? kelurahanC.text).trim();

    RegionItem? _find(List<RegionItem> list, String target) {
      if (target.isEmpty) return null;
      String norm(String s) =>
          s.toLowerCase().replaceAll(RegExp(r'\s+'), ' ').trim();
      final t = norm(target);
      final exact = list.firstWhereOrNull((e) => norm(e.name) == t);
      if (exact != null) return exact;
      return list.firstWhereOrNull((e) {
        final n = norm(e.name);
        return n.startsWith(t) || n.endsWith(t) || n.contains(t);
      });
    }

    // 1) Provinsi
    await fetchProvinsi(); // <-- eksternal, tetap http
    final p = _find(provinsiList, pName);
    if (p == null) return;
    selectedProvinsi.value = p;
    provinsiC.text = p.name;
    await fetchKota(p.code); // eksternal

    // 2) Kota/Kab
    final k = _find(kotaList, kName);
    if (k == null) return;
    selectedKota.value = k;
    kotaC.text = k.name;
    await fetchKecamatan(k.code); // eksternal

    // 3) Kecamatan
    final kc = _find(kecamatanList, kcName);
    if (kc == null) return;
    selectedKecamatan.value = kc;
    kecamatanC.text = kc.name;
    await fetchKelurahan(kc.code); // eksternal

    // 4) Kelurahan
    final kl = _find(kelurahanList, klName);
    if (kl == null) return;
    selectedKelurahan.value = kl;
    kelurahanC.text = kl.name;

    // --- Kodepos (eksternal) ---
    kodeposList.clear();
    selectedKodePos.value = '';
    if (kodePosC.text.trim().isNotEmpty) {
      final kp = kodePosC.text.trim();
      kodeposList.assignAll([kp]);
      selectedKodePos.value = kp;
    }
    await fetchKodeposByKelurahan(kl.name.toLowerCase()); // eksternal
    if (selectedKodePos.value.isNotEmpty) {
      kodePosC.text = selectedKodePos.value;
    }
  }

  void _fillForm(ProfileModel m) {
    namaC.text = m.nama ?? '';
    profesiC.text = m.profesi ?? '';
    emailC.text = m.email ?? '';
    jenisKelaminC.value = m.jenisKelamin;
    tempatLahirC.text = m.tempatLahir ?? '';
    tanggalLahirC.value = m.tanggalLahir;

    alamatC.text = m.alamatDomisili ?? '';
    provinsiC.text = m.provinsi ?? '';
    kotaC.text = m.kota ?? '';
    kecamatanC.text = m.kecamatan ?? '';
    kelurahanC.text = m.kelurahan ?? '';
    kodePosC.text = m.kodePos ?? '';
  }

  // --- Save (BASE URL / internal) ---
  // PUT /api/Profile/{id}
  Future<void> save() async {
    if (_idCust == null) return;

    // sinkronisasi dari selection → text sebelum kirim
    provinsiC.text = selectedProvinsi.value?.name ?? provinsiC.text;
    kotaC.text = selectedKota.value?.name ?? kotaC.text;
    kecamatanC.text = selectedKecamatan.value?.name ?? kecamatanC.text;
    kelurahanC.text = selectedKelurahan.value?.name ?? kelurahanC.text;
    if (selectedKodePos.value.isNotEmpty) kodePosC.text = selectedKodePos.value;

    saving.value = true;
    try {
      final payload = ProfileModel(
        idCust: _idCust!,
        nama: _orNull(namaC.text),
        profesi: _orNull(profesiC.text),
        email: _orNull(emailC.text),
        jenisKelamin: jenisKelaminC.value,
        tempatLahir: _orNull(tempatLahirC.text),
        tanggalLahir: tanggalLahirC.value,
        alamatDomisili: _orNull(alamatC.text),
        provinsi: _orNull(provinsiC.text),
        kota: _orNull(kotaC.text),
        kecamatan: _orNull(kecamatanC.text),
        kelurahan: _orNull(kelurahanC.text),
        kodePos: _orNull(kodePosC.text),
      );

      // <-- ganti ke ApiClient
      final resp = await _api.put(
        '/Profile/${_idCust!}',
        body: payload.toJson(),
      );

      final ok = resp.statusCode == 200;
      final map = ok ? jsonDecode(resp.body) as Map<String, dynamic> : null;
      final success = ok && (map?['success'] == true);
      final msg =
          (map?['message'] ??
                  (success ? 'Berhasil disimpan' : 'Gagal menyimpan'))
              .toString();

      if (success) {
        final sp = await SharedPreferences.getInstance();
        final nohp = sp.getString('noHp');
        // bikin ulang Map profile sesuai format login
        final updatedProfile = {
          "nama": namaC.text.trim(),
          "email": emailC.text.trim(),
          "profesi": profesiC.text.trim(),
          "jeniS_KELAMIN": jenisKelaminC.value ?? '',
          "tempaT_LAHIR": tempatLahirC.text.trim(),
          "tanggaL_LAHIR": (tanggalLahirC.value?.toIso8601String() ?? ''),
          "alamaT_DOMISILI": alamatC.text.trim(),
          "provinsi": selectedProvinsi.value?.name ?? provinsiC.text.trim(),
          "kota": selectedKota.value?.name ?? kotaC.text.trim(),
          "kecamatan": selectedKecamatan.value?.name ?? kecamatanC.text.trim(),
          "kelurahan": selectedKelurahan.value?.name ?? kelurahanC.text.trim(),
          "kodE_POS": selectedKodePos.value.isNotEmpty
              ? selectedKodePos.value
              : kodePosC.text.trim(),
        };

        await sp.setString('profile_json', jsonEncode(updatedProfile));
        await sp.setString('lastLoginAt', DateTime.now().toIso8601String());

        Get.snackbar(
          'Sukses',
          'Profil berhasil diperbarui',
          backgroundColor: Colors.green.shade50,
          colorText: Colors.green.shade900,
        );

        // refresh state
        profile.value = ProfileModel.fromJson(updatedProfile);
        Get.offAllNamed(
          AppRoutes.DASHBOARD,
          arguments: {'ID_CUST': _idCust, 'noHp': nohp, 'profile': profile},
        );
      } else {
        Get.snackbar(
          'Gagal',
          msg,
          backgroundColor: Colors.red.shade50,
          colorText: Colors.red.shade900,
        );
      }
    } catch (e) {
      Get.snackbar('Error', e.toString());
    } finally {
      saving.value = false;
    }
  }

  String? _orNull(String s) => s.trim().isEmpty ? null : s.trim();

  @override
  void onClose() {
    namaC.dispose();
    profesiC.dispose();
    emailC.dispose();
    tempatLahirC.dispose();
    alamatC.dispose();
    provinsiC.dispose();
    kotaC.dispose();
    kecamatanC.dispose();
    kelurahanC.dispose();
    kodePosC.dispose();
    super.onClose();
  }

  // --- Handlers untuk interaksi user di dropdown (manual select) ---
  Future<void> selectProvinsi(RegionItem? p) async {
    selectedProvinsi.value = p;
    _resetSetelahProvinsi();

    if (p != null) {
      await fetchKota(p.code); // eksternal
      provinsiC.text = p.name;
    }
  }

  Future<void> selectKota(RegionItem? k) async {
    selectedKota.value = k;
    _resetSetelahKota();

    if (k != null) {
      await fetchKecamatan(k.code); // eksternal
      kotaC.text = k.name;
    }
  }

  Future<void> selectKecamatan(RegionItem? kc) async {
    selectedKecamatan.value = kc;
    _resetSetelahKecamatan();

    if (kc != null) {
      await fetchKelurahan(kc.code); // eksternal
      kecamatanC.text = kc.name;
    }
  }

  Future<void> selectKelurahan(RegionItem? kl) async {
    selectedKelurahan.value = kl;

    _resetKodepos();
    kodeposList.clear();
    selectedKodePos.value = '';
    if (kl == null) {
      kodePosC.text = '';
      return;
    }

    kelurahanC.text = kl.name;

    if (kodePosC.text.trim().isNotEmpty) {
      final kp = kodePosC.text.trim();
      kodeposList.assignAll([kp]);
      selectedKodePos.value = kp;
    }

    await fetchKodeposByKelurahan(kl.name.toLowerCase()); // eksternal

    if (selectedKodePos.value.isNotEmpty) {
      kodePosC.text = selectedKodePos.value;
    }
  }

  // --- API wilayah (EKSTERNAL: tetap http) ---
  Future<void> fetchProvinsi() async {
    try {
      isLoadingProvinsi.value = true;
      final r = await http
          .get(Uri.parse('https://wilayah.id/api/provinces.json'))
          .timeout(const Duration(seconds: 20));
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        provinsiList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat provinsi (${r.statusCode})');
      }
    } finally {
      isLoadingProvinsi.value = false;
    }
  }

  Future<void> fetchKota(String provCode) async {
    if (provCode.isEmpty || provCode.toLowerCase() == 'null') return;
    try {
      isLoadingKota.value = true;
      _lastProvReq = provCode;
      final r = await http
          .get(Uri.parse('https://wilayah.id/api/regencies/$provCode.json'))
          .timeout(const Duration(seconds: 20));
      if (_lastProvReq != provCode) return; // stale response
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kotaList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kota/kab (${r.statusCode})');
      }
    } finally {
      if (_lastProvReq == provCode) isLoadingKota.value = false;
    }
  }

  Future<void> fetchKecamatan(String kotaCode) async {
    try {
      isLoadingKecamatan.value = true;
      _lastKotaReq = kotaCode;
      final r = await http
          .get(Uri.parse('https://wilayah.id/api/districts/$kotaCode.json'))
          .timeout(const Duration(seconds: 20));
      if (_lastKotaReq != kotaCode) return; // stale response
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kecamatanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kecamatan (${r.statusCode})');
      }
    } finally {
      if (_lastKotaReq == kotaCode) isLoadingKecamatan.value = false;
    }
  }

  Future<void> fetchKelurahan(String kecCode) async {
    try {
      isLoadingKelurahan.value = true;
      _lastKecReq = kecCode;
      final r = await http
          .get(Uri.parse('https://wilayah.id/api/villages/$kecCode.json'))
          .timeout(const Duration(seconds: 20));
      if (_lastKecReq != kecCode) return; // stale response
      if (r.statusCode == 200) {
        final data = (json.decode(r.body)['data'] as List);
        kelurahanList.value = data.map((e) => RegionItem.fromJson(e)).toList();
      } else {
        _toast('Error', 'Gagal memuat kelurahan (${r.statusCode})');
      }
    } finally {
      if (_lastKecReq == kecCode) isLoadingKelurahan.value = false;
    }
  }

  Future<void> fetchKodeposByKelurahan(String kelurahanLowerCase) async {
    try {
      isLoadingKodepos.value = true;
      _lastKelReq = kelurahanLowerCase;
      final url = Uri.parse(
        'https://kodepos.vercel.app/search?q=$kelurahanLowerCase',
      );
      final r = await http.get(url).timeout(const Duration(seconds: 20));
      if (_lastKelReq != kelurahanLowerCase) return; // stale response
      if (r.statusCode == 200) {
        final decoded = json.decode(r.body);
        final data = (decoded['data'] as List?) ?? <dynamic>[];
        final result = data.map((e) => e['code'].toString()).toSet().toList();
        kodeposList.value = result;
        selectedKodePos.value = result.isNotEmpty ? result.first : '';
      } else {
        _toast('Error', 'Gagal ambil kode pos (${r.statusCode})');
      }
    } catch (e) {
      _toast('Error', 'Terjadi kesalahan saat ambil kode pos: $e');
    } finally {
      if (_lastKelReq == kelurahanLowerCase) isLoadingKodepos.value = false;
    }
  }

  void _resetSetelahProvinsi() {
    selectedKota.value = null;
    selectedKecamatan.value = null;
    selectedKelurahan.value = null;
    kotaList.clear();
    kecamatanList.clear();
    kelurahanList.clear();
    _resetKodepos();
  }

  void _resetSetelahKota() {
    selectedKecamatan.value = null;
    selectedKelurahan.value = null;
    kecamatanList.clear();
    kelurahanList.clear();
    _resetKodepos();
  }

  void _resetSetelahKecamatan() {
    selectedKelurahan.value = null;
    kelurahanList.clear();
    _resetKodepos();
  }

  void _resetKodepos() {
    kodeposList.clear();
    selectedKodePos.value = '';
    kodePosC.text = '';
  }

  void _toast(String t, String m) => Get.snackbar(t, m);
}
