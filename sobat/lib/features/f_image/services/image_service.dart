import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/image_model.dart';
import 'package:sobat/services/api_client.dart'; // <-- ApiClient

class ImagesApi {
  ImagesApi(this.baseUrl, {ApiClient? api}) : _api = api ?? ApiClient();

  final String baseUrl; // contoh: http://192.168.16.50:5106/api
  final ApiClient _api;

  Future<List<SobImage>> fetchByType(
    String type, {
    bool onlyActive = true,
  }) async {
    // build absolute URL agar kompatibel dengan ApiClient._uri (yang mendeteksi absolute)
    final qp = {'type': type, 'onlyActive': onlyActive.toString()};
    final qs = Uri(queryParameters: qp).query;
    final url = baseUrl.endsWith('/')
        ? '${baseUrl}Image/list?$qs'
        : '$baseUrl/Image/list?$qs';

    final resp = await _api.get(url); // <-- auto Authorization & refresh

    if (resp.statusCode != 200) {
      throw Exception('Server ${resp.statusCode}');
    }

    final map = jsonDecode(resp.body) as Map<String, dynamic>;
    if (map['success'] != true) {
      throw Exception(map['message'] ?? 'Gagal mengambil data $type');
    }

    final list =
        (map['data'] as List?)?.cast<Map<String, dynamic>>() ?? const [];
    return list.map((e) => SobImage.fromJson(e)).toList();
  }
}
