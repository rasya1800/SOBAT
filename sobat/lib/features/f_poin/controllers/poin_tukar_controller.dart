import 'dart:convert';
import 'package:get/get.dart';
import 'package:intl/intl.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:sobat/features/f_poin/models/ayopop_product.dart';
import '../../f_dashboard/controllers/dashboard_controller.dart';
import 'package:flutter/material.dart';
import '/configs/app_routes.dart';
import 'package:flutter/services.dart';
import 'package:flutter/foundation.dart';
import 'package:collection/collection.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- atau: package:sobat/core/api_client.dart

enum RedeemProvider { pulsa, gopay, ovo, dana, shopeepay }

// Normalizer: huruf kecil + hapus spasi, tanda minus, kurung
String _norm(String s) => s.toLowerCase().replaceAll(RegExp(r'[\s\-\(\)]'), '');

class NominalOption {
  final int amount; // Rupiah
  final int cost; // point
  final String? name;
  final int? productId; // ID (idPoint) dari backend

  const NominalOption({
    required this.amount,
    required this.cost,
    this.name,
    this.productId,
  });
}

class PoinTukarController extends GetxController {
  static const _apiBase = '${AppConstants.apiUrl}';
  final _api = ApiClient(); // <-- gunakan ApiClient

  final walletError = RxnString();
  final _walletPhoneValid = false.obs;
  bool get isWalletPhoneValid {
    _walletPhoneValid.value; // sentuh agar Obx subscribe
    return _walletPhoneValid.value;
  }

  // daftar produk dari Ayopop (via backend kamu)
  final ayopopProducts = <AyopopProduct>[].obs;
  final ayopopOptions = <NominalOption>[].obs;

  final Map<RedeemProvider, List<String>> _billerAliases = {
    RedeemProvider.gopay: ['GO-PAY (Konsumen)'],
    RedeemProvider.ovo: ['Top Up OVO'],
    RedeemProvider.dana: ['Dana'],
    RedeemProvider.shopeepay: ['ShopeePay'],
    RedeemProvider.pulsa: [
      'Telkomsel',
      'Indosat',
      'XL',
      'Tri',
      'Smartfren',
      'Axis',
    ],
  };

  String? _detectOperatorByMsisdn(String raw) {
    final p = _normalizeMsisdn(raw);
    for (final e in _prefixByOp.entries) {
      if (e.value.any((pre) => p.startsWith(pre))) return e.key;
    }
    return null;
  }

  bool _matchBiller(String biller, List<String> aliases) {
    final b = _norm(biller);
    return aliases.any((a) => b.contains(_norm(a)));
  }

  Future<void> fetchAyopopProductsFor(
    RedeemProvider provider, {
    String? pulsaOperator,
  }) async {
    // tentukan hint & alias
    List<String>? aliases;
    String? hint;

    if (provider == RedeemProvider.pulsa) {
      final op = pulsaOperator ?? selectedOperator.value;
      if (op == null || op.isEmpty) {
        debugPrint("⚠️ Pulsa: operator belum terdeteksi, skip fetch.");
        return;
      }
      aliases = [op];
      hint = op;
    } else {
      aliases = _billerAliases[provider];
      hint = aliases?.first;
    }

    if (aliases == null || aliases.isEmpty || hint == null) {
      debugPrint("⚠️ Tidak ada alias untuk $provider");
      return;
    }

    try {
      final resp = await _api.post(
        // bisa absolute:
        // '$_apiBase/Points/poin_product',
        // atau relative:
        '/Points/poin_product',
        body: {'biller': hint}, // backend boleh abaikan
      );

      if (resp.statusCode != 200) return;

      final map = jsonDecode(resp.body) as Map<String, dynamic>;
      final ok = map['success'] == true || map['responseCode'] == 200;
      if (!ok) return;

      final data = (map['data'] as List?)?.cast<Map<String, dynamic>>() ?? [];
      var list = data.map((e) => AyopopProduct.fromJson(e)).toList();

      // filter aktif + biller match
      list = list
          .where((p) => p.active && _matchBiller(p.biller ?? '', aliases!))
          .toList();

      // sort by code ASC
      list.sort(
        (a, b) => (a.code ?? '').toLowerCase().compareTo(
          (b.code ?? '').toLowerCase(),
        ),
      );

      ayopopProducts.assignAll(list);

      // map jadi opsi nominal (gunakan name & id produk)
      final opts =
          list
              .map(
                (p) => NominalOption(
                  amount: p.amount,
                  cost: (p.cost ?? 0),
                  name: p.biller?.isNotEmpty == true
                      ? p.biller
                      : '${p.biller ?? ''} ${formatRupiah(p.amount)}',
                  productId: p.id,
                ),
              )
              .toSet()
              .toList()
            ..sort((a, b) => a.amount.compareTo(b.amount));

      ayopopOptions.assignAll(opts);
      _providerOptions[provider] = opts;
      if (selectedProvider.value == provider) selectedOption.value = null;
    } catch (e) {
      debugPrint("❌ Error fetchAyopopProductsFor($provider): $e");
    }
  }

  final isLoading = false.obs;
  final error = RxnString();

  // total point user
  final totalPoint = 0.obs;

  // pilihan user
  final selectedProvider = Rxn<RedeemProvider>();
  final selectedOption = Rxn<NominalOption>();

  String formatRupiah(int v) => NumberFormat.currency(
    locale: 'id_ID',
    symbol: 'Rp ',
    decimalDigits: 0,
  ).format(v);

  String get providerLabel {
    switch (selectedProvider.value) {
      case RedeemProvider.pulsa:
        return 'Pulsa';
      case RedeemProvider.gopay:
        return 'Gopay';
      case RedeemProvider.ovo:
        return 'OVO';
      case RedeemProvider.dana:
        return 'DANA';
      case RedeemProvider.shopeepay:
        return 'Shopee-Pay';
      default:
        return '-';
    }
  }

  bool get enoughPoint =>
      selectedOption.value != null &&
      totalPoint.value >= (selectedOption.value?.cost ?? 0);

  int get rupiahEquivalent => totalPoint.value * 1000; // contoh

  @override
  void onInit() {
    super.onInit();
    fetchTotalPoint();
    _prefillPhoneIfAny();
    ever<RedeemProvider?>(selectedProvider, (p) {
      selectedOption.value = null;
      pulsaError.value = null;
      walletError.value = null;
      amountC.clear();
      _pulsaValid.value = false;
      _walletValid.value = false;

      _lastPulsaOp = null;
      updateWalletPhoneValid();

      if (p == RedeemProvider.gopay ||
          p == RedeemProvider.ovo ||
          p == RedeemProvider.dana ||
          p == RedeemProvider.shopeepay) {
        ayopopOptions.clear();
        fetchAyopopProductsFor(p!);
      }

      if (p == RedeemProvider.pulsa) {
        ayopopOptions.clear();
        updatePulsaValid(); // deteksi operator lalu fetch produk
      }
    });
  }

  Future<void> refresh() async {
    try {
      fetchTotalPoint();
      _prefillPhoneIfAny();
      // trigger kembali efek pada selectedProvider agar opsi reset
      final p = selectedProvider.value;
      selectedProvider.refresh();
      if (p != null) {
        if (p == RedeemProvider.pulsa)
          updatePulsaValid();
        else
          fetchAyopopProductsFor(p);
      }
    } catch (e) {
      Get.snackbar('Refresh gagal', e.toString());
    }
  }

  Future<void> _prefillPhoneIfAny() async {
    final sp = await SharedPreferences.getInstance();
    final noHp = sp.getString('noHp');
    if (noHp != null && noHp.isNotEmpty) {
      phoneC.text = noHp;
    }
  }

  Future<void> fetchTotalPoint() async {
    try {
      final sp = await SharedPreferences.getInstance();
      final idStr = sp.getString('ID_CUST');
      final id = int.tryParse(idStr ?? '');
      if (id == null || id <= 0) return;

      final resp = await _api.get('/Points/check/$id');
      if (resp.statusCode != 200) return;

      final jsonMap = jsonDecode(resp.body) as Map<String, dynamic>;
      if (jsonMap['success'] == true) {
        final data = (jsonMap['data'] ?? {}) as Map<String, dynamic>;
        final p = data['point'] ?? data['Point'] ?? 0;
        totalPoint.value = p is int ? p : int.tryParse('$p') ?? 0;
      }
    } catch (_) {}
  }

  void pickProvider(RedeemProvider p) => selectedProvider.value = p;
  void pickOption(NominalOption o) => selectedOption.value = o;

  // ---------- Pulsa ----------
  final phoneC = TextEditingController();
  final selectedOperator = RxnString();
  final operators = <String>[
    'Telkomsel',
    'Indosat',
    'XL',
    'Tri',
    'Smartfren',
    'Axis',
  ].obs;

  final _pulsaValid = false.obs;
  final pulsaError = RxnString();
  bool get isPulsaValid => _pulsaValid.value;

  // Nominal default (jika belum ada dari Ayopop)
  final List<NominalOption> pulsaOptions = const [
    NominalOption(amount: 10000, cost: 10),
    NominalOption(amount: 25000, cost: 25),
  ];

  static const Map<String, List<String>> _prefixByOp = {
    'Telkomsel': [
      '0811',
      '0812',
      '0813',
      '0821',
      '0822',
      '0823',
      '0851',
      '0852',
      '0853',
    ],
    'Indosat': ['0814', '0815', '0816', '0855', '0856', '0857', '0858'],
    'XL': ['0817', '0818', '0819', '0859', '0877', '0878', '0879'],
    'Tri': ['0895', '0896', '0897', '0898', '0899'],
    'Smartfren': [
      '0881',
      '0882',
      '0883',
      '0884',
      '0885',
      '0886',
      '0887',
      '0888',
      '0889',
    ],
    'Axis': ['0831', '0832', '0833', '0838'],
  };

  void pickOperator(String? op) {
    selectedOperator.value = op;
    updatePulsaValid();
  }

  String _normalizeMsisdn(String raw) {
    var p = raw.replaceAll(RegExp(r'[^0-9]'), '');
    if (p.startsWith('62')) p = '0${p.substring(2)}';
    if (!p.startsWith('0')) p = '0$p';
    return p;
  }

  String? _lastPulsaOp; // cache biar nggak fetch berulang
  void updatePulsaValid() {
    final msisdn = _normalizeMsisdn(phoneC.text);

    pulsaError.value = null;
    _pulsaValid.value = false;

    if (msisdn.length < 10 || msisdn.length > 13) {
      pulsaError.value = 'Panjang nomor harus 10–13 digit.';
      return;
    }

    final op = _detectOperatorByMsisdn(msisdn);
    selectedOperator.value = op; // set otomatis

    if (op == null) {
      pulsaError.value = 'Nomor tidak cocok dengan operator mana pun.';
      return;
    }

    _pulsaValid.value = true;

    // Jika sedang di tab Pulsa dan operator berubah → refresh opsi dari backend
    if (selectedProvider.value == RedeemProvider.pulsa && _lastPulsaOp != op) {
      _lastPulsaOp = op;
      ayopopOptions.clear();
      fetchAyopopProductsFor(RedeemProvider.pulsa, pulsaOperator: op);
    }
  }

  final Map<RedeemProvider, List<NominalOption>> _providerOptions = {
    RedeemProvider.pulsa: [],
    RedeemProvider.gopay: [
      NominalOption(amount: 10000, cost: 12),
      NominalOption(amount: 25000, cost: 30),
    ],
    RedeemProvider.ovo: [
      NominalOption(amount: 10000, cost: 12),
      NominalOption(amount: 25000, cost: 30),
    ],
    RedeemProvider.dana: [
      NominalOption(amount: 20000, cost: 22),
      NominalOption(amount: 50000, cost: 60),
    ],
    RedeemProvider.shopeepay: [
      NominalOption(amount: 50000, cost: 60),
      NominalOption(amount: 100000, cost: 110),
    ],
  };

  List<NominalOption> optionsFor(RedeemProvider p) {
    return _providerOptions[p] ?? pulsaOptions;
  }

  bool _isEwallet(RedeemProvider p) =>
      p == RedeemProvider.gopay ||
      p == RedeemProvider.ovo ||
      p == RedeemProvider.dana ||
      p == RedeemProvider.shopeepay;

  List<NominalOption> get currentOptions {
    final p = selectedProvider.value;
    if (p == null) return const [];
    if (p == RedeemProvider.pulsa || _isEwallet(p)) {
      ayopopOptions.length; // sentuh Rx
      return ayopopOptions;
    }
    return optionsFor(p);
  }

  // ---------- E-Wallet ----------
  final amountC = TextEditingController(); // nominal rupiah yg diketik user
  final _walletValid = false.obs; // status validasi input ewallet
  bool get isGopayValid => _walletValid.value; // helper
  bool get isOvoValid => _walletValid.value; // helper

  void updateGopayValid() {
    final msisdn = _normalizeMsisdn(phoneC.text);
    walletError.value = null;
    _walletValid.value = false;

    final okPhone =
        msisdn.startsWith('08') && msisdn.length >= 10 && msisdn.length <= 13;
    if (!okPhone) {
      walletError.value = 'Nomor GoPay harus diawali 08 dan 10–13 digit.';
      selectedOption.value = null;
      return;
    }

    final raw = amountC.text.replaceAll(RegExp(r'[^0-9]'), '');
    final amount = int.tryParse(raw) ?? 0;

    if (amount < 10000) {
      walletError.value = 'Minimal top up Rp 10.000.';
      selectedOption.value = null;
      return;
    }
    if (amount % 1000 != 0) {
      walletError.value = 'Nominal harus kelipatan Rp 1.000.';
      selectedOption.value = null;
      return;
    }

    final points = amount ~/ 1000;
    selectedOption.value = NominalOption(amount: amount, cost: points);
    _walletValid.value = true;
  }

  void updateOvoValid() {
    final msisdn = _normalizeMsisdn(phoneC.text);
    walletError.value = null;
    _walletValid.value = false;

    final okPhone =
        msisdn.startsWith('08') && msisdn.length >= 10 && msisdn.length <= 13;
    if (!okPhone) {
      walletError.value = 'Nomor OVO harus diawali 08 dan 10–13 digit.';
      selectedOption.value = null;
      return;
    }

    final raw = amountC.text.replaceAll(RegExp(r'[^0-9]'), '');
    final amount = int.tryParse(raw) ?? 0;

    if (amount < 10000) {
      walletError.value = 'Minimal top up Rp 10.000.';
      selectedOption.value = null;
      return;
    }
    if (amount % 1000 != 0) {
      walletError.value = 'Nominal harus kelipatan Rp 1.000.';
      selectedOption.value = null;
      return;
    }

    final points = amount ~/ 1000;
    selectedOption.value = NominalOption(amount: amount, cost: points);
    _walletValid.value = true;
  }

  // perbarui isAdditionalInputValid agar e-wallet ikut divalidasi
  bool get isAdditionalInputValid {
    final p = selectedProvider.value;
    if (p == RedeemProvider.pulsa) return isPulsaValid;
    if (_isEwallet(p!)) return isWalletPhoneValid;
    return true;
  }

  // panggil ini saat user mengetik nomor e-wallet
  void updateWalletPhoneValid() {
    final msisdn = _normalizeMsisdn(phoneC.text);
    walletError.value = null;
    _walletPhoneValid.value = false;

    final ok =
        msisdn.startsWith('08') && msisdn.length >= 10 && msisdn.length <= 13;
    if (!ok) {
      walletError.value = 'Nomor harus diawali 08 dan 10–13 digit.';
      return;
    }
    _walletPhoneValid.value = true;
  }

  Future<bool> submitRedeem() async {
    if (selectedProvider.value == null || selectedOption.value == null) {
      Get.snackbar('Info', 'Pilih tujuan dan nominal dulu.');
      return false;
    }
    if (!enoughPoint) {
      Get.snackbar('Gagal', 'Poin tidak cukup.');
      return false;
    }

    isLoading.value = true;
    var ok = false;
    String msg = '';

    try {
      final sp = await SharedPreferences.getInstance();
      final idStr = sp.getString('ID_CUST');
      final customerId = int.tryParse(idStr ?? '') ?? 0;

      final body = {
        "customerId": customerId,
        "idPoint": selectedOption.value!.productId,
        "hp": phoneC.text,
        "username": customerId,
      };

      final resp = await _api.post('/Points/redeem', body: body);

      if (resp.statusCode < 200 || resp.statusCode >= 300) {
        msg = 'Server ${resp.statusCode}';
        ok = false;
      } else {
        final map = jsonDecode(resp.body) as Map<String, dynamic>;
        msg = (map['message'] ?? '').toString().trim();

        // sukses jika pesan persis 'Ok'
        ok = msg == 'Ok';
        // atau fleksibel:
        // ok = (map['success'] == true) || msg.toLowerCase() == 'ok';
      }

      Get.defaultDialog(
        title: ok ? "Sukses" : "Gagal",
        backgroundColor: ok ? Colors.green.shade50 : Colors.red.shade50,
        titleStyle: TextStyle(
          color: ok ? Colors.green.shade900 : Colors.red.shade900,
          fontWeight: FontWeight.bold,
        ),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(
              ok ? Icons.check_circle : Icons.close,
              color: ok ? Colors.green : Colors.red,
              size: 60,
            ),
            const SizedBox(height: 12),
            Text(
              msg,
              textAlign: TextAlign.center,
              style: TextStyle(
                color: ok ? Colors.green.shade900 : Colors.red.shade900,
                fontSize: 16,
              ),
            ),
          ],
        ),
        radius: 12,
      );

      if (ok) {
        await fetchTotalPoint();
        Get.offAllNamed(AppRoutes.DASHBOARD);
        return true;
      } else {
        return false;
      }
    } catch (e) {
      Get.snackbar('Error', e.toString());
      return false;
    } finally {
      isLoading.value = false;
    }
  }

  @override
  void onClose() {
    phoneC.dispose();
    amountC.dispose();
    super.onClose();
  }
}
