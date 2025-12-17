import 'dart:async';
import 'dart:convert';

import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:url_launcher/url_launcher_string.dart';
import 'package:webview_flutter/webview_flutter.dart';

import '../models/catalog_model.dart';
import 'package:sobat/configs/app_routes.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- pakai ApiClient

class CatalogController extends GetxController {
  // ===== API client dengan auto auth/refresh =====
  final _api = ApiClient();

  // state
  final isLoading = false.obs;
  final progress = 0.0.obs; // 0..1 untuk progress ringan di AppBar
  final error = RxnString();

  // data
  final query = ''.obs;
  final products = <CatalogModel>[].obs;

  Timer? _debounce;
  String? _lastReqKey; // cegah race-condition di debounce

  List<CatalogModel> get filteredItems {
    final q = query.value.trim().toLowerCase();
    if (q.isEmpty) return products.toList();
    return products
        .where((e) => e.nameProduct.toLowerCase().contains(q))
        .toList();
  }

  // lifecycle
  @override
  void onInit() {
    super.onInit();
    fetchProducts(); // fetch awal

    // debounce pencarian -> hit API lagi
    ever<String>(query, (q) {
      _debounce?.cancel();
      _debounce = Timer(const Duration(milliseconds: 400), () {
        fetchProducts(q: q);
      });
    });
  }

  @override
  void onClose() {
    _debounce?.cancel();
    super.onClose();
  }

  // UI handlers
  void setQuery(String v) => query.value = v;
  Future<void> reload() => fetchProducts(q: query.value);

  Future<void> openInBrowser() async {
    const url = 'https://aquaproof.co.id/products';
    final ok = await launchUrlString(url, mode: LaunchMode.externalApplication);
    if (!ok) error.value = 'Tidak bisa membuka: $url';
  }

  // kalau mau null-safe, izinkan null dan handle balik
  Future<void> openItem(CatalogModel? item) async {
    if (item == null) {
      Get.offAllNamed(AppRoutes.CATALOG);
      return;
    }
    Get.toNamed(AppRoutes.CATALOGDETAIL, arguments: item);
  }

  // ====== FETCH API (via ApiClient) ======
  Future<void> fetchProducts({String? q}) async {
    try {
      isLoading.value = true;
      error.value = null;
      progress.value = 0.2;

      // siapkan query string (?code=...)
      final qp = <String, String>{};
      if (q != null && q.trim().isNotEmpty) {
        qp['code'] = q.trim();
      }
      final queryStr = qp.isEmpty ? '' : '?${Uri(queryParameters: qp).query}';

      // kunci request untuk antisipasi balasan usang (stale) dari request sebelumnya
      final reqKey = DateTime.now().microsecondsSinceEpoch.toString();
      _lastReqKey = reqKey;

      // panggil endpoint internal tanpa base URL (ApiClient akan gabungkan)
      final resp = await _api.get('/Product/list$queryStr');

      // jika ada request baru menyusul, abaikan hasil lama
      if (_lastReqKey != reqKey) return;

      progress.value = 0.6;

      if (resp.statusCode != 200) {
        throw Exception('Server ${resp.statusCode}');
      }

      final jsonMap = jsonDecode(resp.body) as Map<String, dynamic>;
      final success = jsonMap['success'] == true;
      if (!success) throw Exception(jsonMap['message'] ?? 'Gagal memuat data');

      final list =
          (jsonMap['data'] as List?)?.cast<Map<String, dynamic>>() ?? [];
      final parsed = list.map((e) => CatalogModel.fromJson(e)).toList();

      products.assignAll(parsed);
      progress.value = 1.0;
    } catch (e) {
      error.value = e.toString();
      Get.snackbar('Error', 'Gagal memuat', backgroundColor: Colors.white);
    } finally {
      await Future.delayed(const Duration(milliseconds: 200));
      isLoading.value = false;
      progress.value = 0.0;
    }
  }
}
