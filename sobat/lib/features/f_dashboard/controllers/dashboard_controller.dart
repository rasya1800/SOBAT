// lib/features/f_dashboard/controllers/dashboard_controller.dart
import 'package:get/get.dart';
import 'package:flutter/material.dart';
import 'package:get_storage/get_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'dart:async';
import 'dart:convert';
import 'package:sobat/configs/app_routes.dart';
import '../../f_image/services/image_service.dart';
import '../../f_image/models/image_model.dart';
import 'package:flutter_svg/flutter_svg.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- pakai ApiClient

class DashboardController extends GetxController {
  // ======= STATE / DATA =======
  final poin = 0.obs;

  static const baseApi = '${AppConstants.apiUrl}';
  final isLoggedIn = false.obs;
  final currentIndex = 0.obs;

  final _api = ApiClient(); // <-- client dengan auto auth/refresh

  Timer? _timer;
  final loading = true.obs;

  final idCust = RxnInt();
  final noHp = ''.obs;
  final profile = Rxn<Map<String, dynamic>>(); // profil plain

  // ====== Images API ======
  late final ImagesApi _imagesApi = ImagesApi(baseApi);

  // PROMO
  final promos = <SobImage>[].obs;
  final isLoadingPromo = true.obs;
  final promoError = RxnString();
  late final PageController promoPageController;
  int _currentPromoPage = 0;

  // ARTICLE
  final articles = <SobImage>[].obs;
  final isLoadingArticle = true.obs;
  final articleError = RxnString();
  late final PageController artikelPageController;
  int _currentArticlePage = 0;

  Timer? _promoTimer;
  Timer? _articleTimer;

  // ======= LIFECYCLE =======
  @override
  void onInit() {
    super.onInit();

    artikelPageController = PageController();
    promoPageController = PageController();

    // load awal
    refreshPoint();
    _loadPromos();
    _loadArticles();
    _init();

    // auto slide
    _promoTimer = Timer.periodic(const Duration(seconds: 4), (_) {
      final count = promos.length;
      if (count <= 1) return;
      _currentPromoPage = (_currentPromoPage + 1) % count;
      promoPageController.animateToPage(
        _currentPromoPage,
        duration: const Duration(milliseconds: 300),
        curve: Curves.easeInOut,
      );
    });

    _articleTimer = Timer.periodic(const Duration(seconds: 5), (_) {
      final count = articles.length;
      if (count <= 1) return;
      _currentArticlePage = (_currentArticlePage + 1) % count;
      artikelPageController.animateToPage(
        _currentArticlePage,
        duration: const Duration(milliseconds: 300),
        curve: Curves.easeIn,
      );
    });
  }

  @override
  void onClose() {
    _promoTimer?.cancel();
    _articleTimer?.cancel();
    promoPageController.dispose();
    artikelPageController.dispose();
    super.onClose();
  }

  // ====== fetch dari API /api/Image/list?type=PROMO ======
  Future<void> _loadPromos() async {
    isLoadingPromo.value = true;
    promoError.value = null;
    try {
      final list = await _imagesApi.fetchByType('PROMO', onlyActive: true);
      promos.assignAll(list);
      _currentPromoPage = 0;
    } catch (e) {
      promoError.value = e.toString();
      promos.clear();
    } finally {
      isLoadingPromo.value = false;
    }
  }

  // ====== fetch dari API /api/Image/list?type=ARTICLE ======
  Future<void> _loadArticles() async {
    isLoadingArticle.value = true;
    articleError.value = null;
    try {
      final list = await _imagesApi.fetchByType('ARTIKEL', onlyActive: true);
      articles.assignAll(list);
      _currentArticlePage = 0;
    } catch (e) {
      articleError.value = e.toString();
      articles.clear();
    } finally {
      isLoadingArticle.value = false;
    }
  }

  // tarik ulang semuanya untuk pull-to-refresh
  Future<void> refreshDashboard() async {
    await Future.wait([refreshPoint(), _loadPromos(), _loadArticles()]);
  }

  // ======= INIT SESSION =======
  Future<void> _init() async {
    refreshPoint();
    loading.value = true;
    try {
      final args = (Get.arguments is Map)
          ? Get.arguments as Map
          : <String, dynamic>{};

      // ID_CUST dari args / SharedPreferences
      final rawId = args['ID_CUST'];
      if (rawId is int) {
        idCust.value = rawId;
      } else if (rawId is String) {
        idCust.value = int.tryParse(rawId);
      }

      final sp = await SharedPreferences.getInstance();
      if (idCust.value == null) {
        final idStr = sp.getString('ID_CUST');
        if (idStr != null) idCust.value = int.tryParse(idStr);
      }

      // noHp dari args / SharedPreferences
      noHp.value = (args['noHp'] ?? '').toString();
      if (noHp.value.isEmpty) {
        noHp.value = sp.getString('noHp') ?? '';
      }

      // Profile dari args / SharedPreferences
      if (args['profile'] is Map<String, dynamic>) {
        profile.value = args['profile'] as Map<String, dynamic>;
      } else {
        final savedJson = sp.getString('profile_json');
        if (savedJson != null && savedJson.isNotEmpty) {
          try {
            profile.value = jsonDecode(savedJson);
          } catch (_) {}
        }
      }

      // simpan ulang jika ada yang baru
      if (profile.value != null) {
        await sp.setString('profile_json', jsonEncode(profile.value));
      }

      // isi nama & telp langsung (untuk ProfileBanner)
      final p = profile.value;
      final namaStr = (p?['nama'] ?? p?['NAMA'] ?? '').toString();
      final telpStr = noHp.value;

      // ✅ update reactive field
      isLoggedIn.value =
          (idCust.value != null && idCust.value != 0) || namaStr.isNotEmpty;

      debugPrint(
        "🟢 Dashboard init: idCust=${idCust.value}, nama=$namaStr, noHp=$telpStr, isLoggedIn=${isLoggedIn.value}",
      );
    } finally {
      loading.value = false;
    }
  }

  // ======= NAV =======
  void changeTab(int index) => currentIndex.value = index;

  // ======= GETTERS untuk UI =======
  String get nama {
    final p = profile.value;
    if (p == null) return '-';
    return (p['NAMA'] ?? p['nama'] ?? p['Nama'] ?? '-') as String;
  }

  String get email {
    final p = profile.value;
    if (p == null) return '-';
    return (p['EMAIL'] ?? p['email'] ?? p['Email'] ?? '-') as String;
  }

  String get telp => noHp.value.isEmpty ? '-' : noHp.value;

  // ======= AUTH =======
  Future<void> logout() async {
    final sp = await SharedPreferences.getInstance();
    await sp.remove('noHp');
    await sp.remove('ID_CUST');
    await sp.remove('profile_json');
    await sp.remove('lastLoginAt');

    // hapus juga token auth
    await sp.remove('accessToken');
    await sp.remove('refreshToken');
    await sp.remove('accessTokenExpUtc');

    Get.offAllNamed(AppRoutes.AUTH);
  }

  // ======= API: Refresh Poin (via ApiClient) =======
  Future<void> refreshPoint() async {
    try {
      int? id = idCust.value;
      if (id == null) {
        final sp = await SharedPreferences.getInstance();
        final idStr = sp.getString('ID_CUST');
        if (idStr != null) id = int.tryParse(idStr);
      }
      if (id == null || id <= 0) return; // belum login

      final resp = await _api.get('/Points/check/$id');
      if (resp.statusCode != 200) return;

      final data = jsonDecode(resp.body);

      if (data['success'] == true && data['data'] != null) {
        final d = data['data'] as Map<String, dynamic>;
        int parsed = 0;
        final pv = d['point'] ?? d['Point'];
        if (pv is int) parsed = pv;
        if (pv is String) parsed = int.tryParse(pv) ?? 0;
        poin.value = parsed;
      }
    } catch (_) {
      poin.value = 0;
    }
  }

  Future<void> refreshafterlogin() async {
    await _init();
  }
}
