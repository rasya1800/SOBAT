import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/tnc_model.dart';
import '../models/onboard_tnc_model.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path

class TncApi {
  TncApi(this.baseUrl);
  final String baseUrl; // ex: 'https://acum-sobat-dev.azurewebsites.net/api'
  final _api = ApiClient(); // <-- tambah ini

  Future<List<TncModel>> fetchList() async {
    final resp = await _api.get(
      '/TermAndCondition/list',
    ); // <-- pakai ApiClient

    // final uri = Uri.parse('$baseUrl/TermAndCondition/list');
    // final resp = await http.get(uri).timeout(const Duration(seconds: 15));

    if (resp.statusCode != 200) {
      throw Exception('Server ${resp.statusCode}');
    }

    final map = jsonDecode(resp.body) as Map<String, dynamic>;
    if (map['success'] != true) {
      throw Exception(map['message'] ?? 'Gagal memuat TnC');
    }

    final data = (map['data'] as List?)?.cast<Map<String, dynamic>>() ?? [];
    return data.map((e) => TncModel.fromJson(e)).toList();
    // Backend sudah filter STATUS=1 & order by NO_URUT ASC
  }

  Future<List<OnboardTncModel>> fetchOnboardList() async {
    final uri = Uri.parse(
      'https://acum-sobat-dev.azurewebsites.net/api/TermAndCondition/listtncpp',
    );
    final resp = await http.get(uri).timeout(const Duration(seconds: 15));

    if (resp.statusCode != 200) {
      throw Exception('Server error: ${resp.statusCode}');
    }

    final List<dynamic> jsonList = jsonDecode(resp.body);
    return jsonList.map((e) => OnboardTncModel.fromJson(e)).toList();
  }
}
