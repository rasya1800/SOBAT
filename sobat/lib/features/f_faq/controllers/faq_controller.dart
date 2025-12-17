// lib/features/f_faq/controllers/faq_controller.dart
import 'dart:convert';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import '../models/faq_model.dart';
import '../../../constants/constant.dart';
import 'dart:async';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path

class FaqController extends GetxController {
  // ganti sesuai base API kamu
  final _api = ApiClient(); // <-- tambah ini

  // static const String baseApi = '${AppConstants.apiUrl}'; // sesuaikan

  final isLoading = true.obs;
  final error = RxnString();
  final query = ''.obs;

  final faqs = <FaqModel>[].obs;

  List<FaqModel> get filtered {
    final q = query.value.trim().toLowerCase();
    if (q.isEmpty) return faqs;
    return faqs
        .where(
          (e) =>
              e.question.toLowerCase().contains(q) ||
              e.answer.toLowerCase().contains(q),
        )
        .toList();
  }

  @override
  void onInit() {
    super.onInit();
    fetchFaqs();
  }

  Future<void> fetchFaqs() async {
    isLoading.value = true;
    error.value = null;
    try {
      final resp = await _api.get(
        '/FAQ/list?onlyActive=true',
      ); // <-- pakai ApiClient

      if (resp.statusCode != 200) {
        throw 'Server ${resp.statusCode}';
      }

      final map = jsonDecode(resp.body) as Map<String, dynamic>;
      if (map['success'] != true) {
        throw (map['message'] ?? 'Gagal memuat FAQ').toString();
      }

      final list = (map['data'] as List?)?.cast<Map<String, dynamic>>() ?? [];
      final parsed = list.map((e) => FaqModel.fromJson(e)).toList();
      faqs.assignAll(parsed);
    } catch (e) {
      error.value = e.toString();
      faqs.clear();
    } finally {
      isLoading.value = false;
    }
  }

  void setQuery(String v) => query.value = v;
}
