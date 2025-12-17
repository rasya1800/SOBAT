import 'dart:convert';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import '../models/privacy_model.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path

class PrivacyController extends GetxController {
  // Ganti jika base API berbeda
  final _api = ApiClient(); // <-- tambah ini

  // static const String _apiBase = '${AppConstants.apiUrl}';

  final isLoading = true.obs;
  final error = RxnString();
  final items = <PrivacyModel>[].obs;

  // pencarian sederhana
  final query = ''.obs;

  List<PrivacyModel> get filtered {
    final q = query.value.trim().toLowerCase();
    if (q.isEmpty) return items.toList();
    return items
        .where(
          (e) =>
              e.title.toLowerCase().contains(q) ||
              e.descHtml.toLowerCase().contains(q),
        )
        .toList();
  }

  @override
  void onInit() {
    super.onInit();
    fetchPrivacy();
  }

  Future<void> fetchPrivacy() async {
    isLoading.value = true;
    error.value = null;

    try {
      final resp = await _api.get(
        '/Privacy/list?OnlyActive=true',
      ); // <-- pakai ApiClient

      if (resp.statusCode != 200) {
        throw 'Server ${resp.statusCode}';
      }

      final map = jsonDecode(resp.body) as Map<String, dynamic>;
      final ok = map['success'] == true;
      if (!ok) throw (map['message'] ?? 'Gagal memuat data');

      final list = (map['data'] as List? ?? [])
          .cast<Map<String, dynamic>>()
          .map((e) => PrivacyModel.fromJson(e))
          .toList();

      items.assignAll(list);
    } catch (e) {
      error.value = e.toString();
    } finally {
      isLoading.value = false;
    }
  }

  void setQuery(String v) => query.value = v;
}
