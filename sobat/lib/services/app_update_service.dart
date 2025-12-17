import 'dart:convert';
import 'dart:io';
import 'package:http/http.dart' as http;
import 'package:package_info_plus/package_info_plus.dart';
import '../constants/constant.dart';

class AppConfig {
  final String platform, packageName, latestVersion, updateType, updateUrl;
  final String? message, hashChecksum, decision;
  AppConfig({
    required this.platform,
    required this.packageName,
    required this.latestVersion,
    required this.updateType,
    required this.updateUrl,
    this.message,
    this.hashChecksum,
    this.decision,
  });
  factory AppConfig.fromJson(Map<String, dynamic> j) => AppConfig(
    platform: j['platform'],
    packageName: j['packageName'],
    latestVersion: j['latestVersion'],
    updateType: j['updateType'],
    updateUrl: j['updateUrl'],
    message: j['message'],
    hashChecksum: j['hashChecksum'],
    decision: j['decision'],
  );
}

class AppUpdateService {
  final http.Client _c;
  AppUpdateService({http.Client? client}) : _c = client ?? http.Client();

  Future<({AppConfig? cfg, String current})> check() async {
    final info = await PackageInfo.fromPlatform();
    final current = info.version; // versi APK terpasang
    final platform = Platform.isAndroid ? 'ANDROID' : 'IOS';

    final uri = Uri.parse('${AppConstants.apiUrl}/AppConfig/check').replace(
      queryParameters: {
        'platform': platform,
        'package': info.packageName,
        'current': current,
      },
    );

    final res = await _c.get(uri, headers: {'Accept': 'application/json'});
    if (res.statusCode == 200) {
      final cfg = AppConfig.fromJson(jsonDecode(res.body));
      return (cfg: cfg, current: current);
    }
    return (cfg: null, current: current);
  }

  int compareVersions(String a, String b) {
    List<int> p(String v) =>
        v.split('.').map((s) => int.tryParse(s) ?? 0).toList();
    final av = p(a),
        bv = p(b),
        len = av.length > bv.length ? av.length : bv.length;
    for (var i = 0; i < len; i++) {
      final ai = i < av.length ? av[i] : 0, bi = i < bv.length ? bv[i] : 0;
      if (ai < bi) return -1;
      if (ai > bi) return 1;
    }
    return 0;
  }
}
