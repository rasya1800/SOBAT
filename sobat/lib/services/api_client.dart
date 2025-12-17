import 'dart:async';
import 'dart:convert';
import 'package:get/get.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'package:sobat/configs/app_routes.dart';
import '../constants/constant.dart'; // pastikan AppConstants.apiUrl ada di sini

class ApiClient {
  // ====== kunci penyimpanan token (sama seperti di AuthController) ======
  static const _kAccess = 'accessToken';
  static const _kRefresh = 'refreshToken';
  static const _kAccessExpUtc = 'accessTokenExpUtc';

  // singleton
  static final ApiClient _instance = ApiClient._();
  factory ApiClient() => _instance;
  ApiClient._();

  final Duration _timeout = const Duration(seconds: 25);

  static Completer<bool>? _refreshing; // dedupe parallel refresh

  // ====== public helpers ======
  Future<http.Response> get(String path, {Map<String, String>? headers}) async {
    return _request('GET', path, headers: headers);
  }

  Future<http.Response> post(
    String path, {
    Object? body,
    Map<String, String>? headers,
    bool jsonBody = true,
  }) async {
    return _request(
      'POST',
      path,
      headers: headers,
      body: body,
      jsonBody: jsonBody,
    );
  }

  Future<http.Response> put(
    String path, {
    Object? body,
    Map<String, String>? headers,
    bool jsonBody = true,
  }) async {
    return _request(
      'PUT',
      path,
      headers: headers,
      body: body,
      jsonBody: jsonBody,
    );
  }

  Future<http.Response> delete(
    String path, {
    Object? body,
    Map<String, String>? headers,
    bool jsonBody = true,
  }) async {
    return _request(
      'DELETE',
      path,
      headers: headers,
      body: body,
      jsonBody: jsonBody,
    );
  }

  // ====== core ======
  Future<http.Response> _request(
    String method,
    String path, {
    Map<String, String>? headers,
    Object? body,
    bool jsonBody = true,
  }) async {
    // pre-emptive refresh jika exp dekat/terlewat
    await _ensureAccessValid();

    // kirim pertama kali
    var res = await _send(
      method,
      path,
      headers: headers,
      body: body,
      jsonBody: jsonBody,
    );

    // jika 401 → coba refresh lalu retry sekali
    if (res.statusCode == 401) {
      final ok = await _refreshDedup();
      if (ok) {
        res = await _send(
          method,
          path,
          headers: headers,
          body: body,
          jsonBody: jsonBody,
        );
      } else {
        await _forceLogout('Sesi berakhir. Silakan login ulang.');
      }
    }

    // optionally: kalau 403 dianggap expired juga
    if (res.statusCode == 403) {
      // server kamu boleh pakai 403 utk token invalid
      final ok = await _refreshDedup();
      if (ok) {
        res = await _send(
          method,
          path,
          headers: headers,
          body: body,
          jsonBody: jsonBody,
        );
      } else {
        await _forceLogout('Akses kedaluwarsa. Silakan login ulang.');
      }
    }

    return res;
  }

  Future<http.Response> _send(
    String method,
    String path, {
    Map<String, String>? headers,
    Object? body,
    bool jsonBody = true,
  }) async {
    final uri = _uri(path);
    final finalHeaders = await _authHeaders();
    if (headers != null) finalHeaders.addAll(headers);
    // default JSON untuk POST/PUT/DELETE jika ada body
    if (body != null && jsonBody) {
      finalHeaders.putIfAbsent('Content-Type', () => 'application/json');
      if (body is! String && body is! List<int>) {
        body = jsonEncode(body);
      }
    }

    switch (method) {
      case 'GET':
        return http.get(uri, headers: finalHeaders).timeout(_timeout);
      case 'POST':
        return http
            .post(uri, headers: finalHeaders, body: body)
            .timeout(_timeout);
      case 'PUT':
        return http
            .put(uri, headers: finalHeaders, body: body)
            .timeout(_timeout);
      case 'DELETE':
        return http
            .delete(uri, headers: finalHeaders, body: body)
            .timeout(_timeout);
      default:
        throw UnsupportedError('HTTP method $method tidak didukung');
    }
  }

  Uri _uri(String path) {
    if (path.startsWith('http://') || path.startsWith('https://')) {
      return Uri.parse(path);
    }
    final base = AppConstants.apiUrl; // misal: https://api.domain.com
    if (base.endsWith('/')) {
      return Uri.parse(
        path.startsWith('/') ? '$base${path.substring(1)}' : '$base$path',
      );
    }
    return Uri.parse(path.startsWith('/') ? '$base$path' : '$base/$path');
  }

  // ====== header & token helpers ======
  Future<Map<String, String>> _authHeaders() async {
    final sp = await SharedPreferences.getInstance();
    final access = sp.getString(_kAccess);
    return {
      'Accept': 'application/json',
      if (access != null && access.isNotEmpty)
        'Authorization': 'Bearer $access',
    };
  }

  Future<void> _ensureAccessValid() async {
    final sp = await SharedPreferences.getInstance();
    final expUtcStr = sp.getString(_kAccessExpUtc);
    if (expUtcStr == null || expUtcStr.isEmpty) return;

    try {
      final expUtc = DateTime.parse(expUtcStr).toUtc();
      final now = DateTime.now().toUtc();
      // refresh kalau tinggal <= 15 detik atau sudah lewat
      if (!expUtc.isAfter(now.add(const Duration(seconds: 15)))) {
        await _refreshDedup();
      }
    } catch (_) {
      // jika parsing gagal, biarkan server yg putuskan (401)
    }
  }

  Future<bool> _refreshDedup() async {
    if (_refreshing != null) return _refreshing!.future;
    _refreshing = Completer<bool>();
    final ok = await _refreshOnce();
    _refreshing!.complete(ok);
    _refreshing = null;
    return ok;
  }

  // ====== refresh sekali (tanpa login ulang) ======
  Future<bool> _refreshOnce() async {
    final sp = await SharedPreferences.getInstance();
    final refresh = sp.getString(_kRefresh);
    if (refresh == null || refresh.isEmpty) return false;

    try {
      final res = await http
          .post(
            Uri.parse('${AppConstants.apiUrl}/Auth/auth_refresh'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode({'refreshToken': refresh}),
          )
          .timeout(const Duration(seconds: 15));

      final data = jsonDecode(res.body);
      if (data is Map && data['success'] == true) {
        final tokenObj = data['token'] as Map<String, dynamic>?;
        final access = tokenObj?['accessToken']?.toString();
        final expUtc = tokenObj?['expiresAtUtc']?.toString();
        final newRefresh = data['refreshToken']?.toString();

        if (access != null && newRefresh != null) {
          await sp.setString(_kAccess, access);
          await sp.setString(_kRefresh, newRefresh);
          if (expUtc != null) await sp.setString(_kAccessExpUtc, expUtc);
          return true;
        }
      }
    } catch (_) {}
    return false;
  }

  Future<void> _forceLogout(String reason) async {
    final sp = await SharedPreferences.getInstance();
    await sp.remove(_kAccess);
    await sp.remove(_kRefresh);
    await sp.remove(_kAccessExpUtc);

    // Hindari push login berkali-kali
    if (Get.currentRoute != AppRoutes.AUTHLOGIN) {
      Get.offAllNamed(AppRoutes.AUTHLOGIN, arguments: {'reason': reason});
    }
  }
}
