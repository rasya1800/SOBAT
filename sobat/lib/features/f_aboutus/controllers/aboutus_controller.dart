import 'dart:convert';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import '../models/aboutus_model.dart';
import '/../../constants/constant.dart';
import 'dart:async';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path

class AboutUsController extends GetxController {
  // Ganti kalau punya constant global
  final _api = ApiClient(); // <-- tambah ini

  // static const String _endpoint = '${AppConstants.apiUrl}/AboutUs/list';

  final isLoading = true.obs;
  final error = RxnString();
  final item = Rxn<AboutUsModel>();

  @override
  void onInit() {
    super.onInit();
    fetchAbout();
  }

  Future<void> fetchAbout() async {
    isLoading.value = true;
    error.value = null;
    try {
      // final uri = Uri.parse(_endpoint);
      final resp = await _api.get('/AboutUs/list'); // <-- pakai ApiClient

      // // request pertama dengan Authorization (kalau ada)
      // var resp = await http
      //     .get(uri, headers: await _authHeaders())
      //     .timeout(const Duration(seconds: 15));

      // // jika token expired → refresh → retry sekali
      // if (resp.statusCode == 401) {
      //   final ok = await _refreshOnce();
      //   if (ok) {
      //     resp = await http
      //         .get(uri, headers: await _authHeaders())
      //         .timeout(const Duration(seconds: 15));
      //   }
      // }

      if (resp.statusCode != 200) {
        throw 'Server ${resp.statusCode}';
      }

      final root = jsonDecode(resp.body);
      final data = root['data'];

      AboutUsModel? parsed;
      if (data is Map) {
        parsed = AboutUsModel.fromJson(Map<String, dynamic>.from(data));
      } else if (data is List && data.isNotEmpty) {
        parsed = AboutUsModel.fromJson(
          Map<String, dynamic>.from(data.first as Map),
        );
      }

      item.value = parsed;
    } catch (e) {
      error.value = e.toString();
    } finally {
      isLoading.value = false;
    }
  }
}
