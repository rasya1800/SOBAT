import 'dart:convert';

class ProfileModel {
  final int idCust;
  final int? idCustOtp;
  String? nama;
  String? profesi;
  String? email;
  String? jenisKelamin; // "Laki-laki" / "Perempuan"
  String? tempatLahir;
  DateTime? tanggalLahir;
  String? alamatDomisili;
  String? provinsi;
  String? kota;
  String? kecamatan;
  String? kelurahan;
  String? kodePos;
  bool? isActive;
  int? userUpdate;
  DateTime? lastUpdate;

  ProfileModel({
    required this.idCust,
    this.idCustOtp,
    this.nama,
    this.profesi,
    this.email,
    this.jenisKelamin,
    this.tempatLahir,
    this.tanggalLahir,
    this.alamatDomisili,
    this.provinsi,
    this.kota,
    this.kecamatan,
    this.kelurahan,
    this.kodePos,
    this.isActive,
    this.userUpdate,
    this.lastUpdate,
  });

  // ===== helpers: case-insensitive & normalisasi =====

  static Map<String, dynamic> _lowerKeys(Map<String, dynamic> j) {
    final m = <String, dynamic>{};
    j.forEach((k, v) => m[k.toString().toLowerCase()] = v);
    return m;
  }

  static String? _pickStr(Map<String, dynamic> m, List<String> keys) {
    for (final k in keys) {
      if (m.containsKey(k) && m[k] != null) return m[k].toString();
    }
    return null;
  }

  static int? _pickInt(Map<String, dynamic> m, List<String> keys) {
    final s = _pickStr(m, keys);
    return s == null ? null : int.tryParse(s);
  }

  static DateTime? _pickDate(Map<String, dynamic> m, List<String> keys) {
    final s = _pickStr(m, keys);
    if (s == null || s.trim().isEmpty) return null;
    try {
      return DateTime.parse(s);
    } catch (_) {
      return null;
    }
  }

  static bool? _pickBoolFlexible(Map<String, dynamic> m, List<String> keys) {
    final v = _pickStr(m, keys);
    if (v == null) return null;
    final x = v.trim().toLowerCase();
    if (x == 'true' || x == '1') return true;
    if (x == 'false' || x == '0') return false;
    return null;
  }

  static String? _normalizeGender(String? s) {
    if (s == null) return null;
    // bersihkan spasi/tanda baca, dan perbaiki typo umum
    final raw = s.replaceAll('Lalki-laki', 'Laki-laki');
    final x = raw.toLowerCase().replaceAll(RegExp(r'[^a-z]'), '');
    if (x.contains('lakilaki') || x.contains('pria') || x == 'l')
      return 'Laki-laki';
    if (x.contains('perempuan') || x.contains('wanita') || x == 'p')
      return 'Perempuan';
    return raw;
  }

  // ===== fromJson tolerant =====
  factory ProfileModel.fromJson(Map<String, dynamic> j) {
    final m = _lowerKeys(j);

    final idCust =
        _pickInt(m, ['id_cust', 'iD_CUST'.toLowerCase(), 'idcust']) ?? 0;
    final idCustOtp = _pickInt(m, ['id_cust_otp', 'idcustotp']);

    final nama = _pickStr(m, ['nama', 'name', 'full_name']);
    final profesi = _pickStr(m, ['profesi', 'profession']);
    final email = _pickStr(m, ['email']);

    final jenisKelamin =
        _normalizeGender(
          _pickStr(m, [
            'jenis_kelamin',
            'jenis_kelamin',
            'gender',
            'jenis_kelamIn'.toLowerCase(),
            'jenis_kelamIn'.toLowerCase(),
          ]),
        ) ??
        _normalizeGender(_pickStr(m, ['jenis_kelamin', 'jenis_kelamin']));

    final tempatLahir = _pickStr(m, ['tempat_lahir', 'birth_place']);
    final tanggalLahir = _pickDate(m, ['tanggal_lahir', 'birth_date']);

    final alamatDomisili = _pickStr(m, ['alamat_domisili', 'address']);
    final provinsi = _pickStr(m, ['provinsi', 'province']);
    final kota = _pickStr(m, [
      'kota',
      'regency',
      'kota/kabupaten',
      'kabupaten',
    ]);
    final kecamatan = _pickStr(m, ['kecamatan', 'district']);
    final kelurahan = _pickStr(m, ['kelurahan', 'village']);
    final kodePos = _pickStr(m, ['kode_pos', 'postal_code', 'zipcode']);

    final isActive = _pickBoolFlexible(m, ['isactive']);
    final userUpdate = _pickInt(m, ['userupdate']);
    final lastUpdate = _pickDate(m, ['lastupdate', 'last_update']);

    return ProfileModel(
      idCust: idCust,
      idCustOtp: idCustOtp,
      nama: nama,
      profesi: profesi,
      email: email,
      jenisKelamin: jenisKelamin,
      tempatLahir: tempatLahir,
      tanggalLahir: tanggalLahir,
      alamatDomisili: alamatDomisili,
      provinsi: provinsi,
      kota: kota,
      kecamatan: kecamatan,
      kelurahan: kelurahan,
      kodePos: kodePos,
      isActive: isActive,
      userUpdate: userUpdate,
      lastUpdate: lastUpdate,
    );
  }

  Map<String, dynamic> toJson() => {
    "ID_CUST": idCust,
    "ID_CUST_OTP": idCustOtp,
    "NAMA": nama,
    "PROFESI": profesi,
    "EMAIL": email,
    "JENIS_KELAMIN": jenisKelamin,
    "TEMPAT_LAHIR": tempatLahir,
    "TANGGAL_LAHIR": tanggalLahir?.toIso8601String(),
    "ALAMAT_DOMISILI": alamatDomisili,
    "PROVINSI": provinsi,
    "KOTA": kota,
    "KECAMATAN": kecamatan,
    "KELURAHAN": kelurahan,
    "KODE_POS": kodePos,
    "ISACTIVE": isActive,
    // USERUPDATE & LASTUPDATE biasanya server yang set
  };

  static String encode(ProfileModel m) => jsonEncode(m.toJson());
}
