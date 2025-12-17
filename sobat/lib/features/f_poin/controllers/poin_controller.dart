import 'dart:convert';
import 'package:get/get.dart';
import 'package:intl/intl.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../models/poin_model.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path ApiClient

// === Tambahan: enum & state filter ===
enum TimeRange { all, oneMonth, threeMonths, oneYear }

class PoinController extends GetxController {
  // ===== deps
  final _api = ApiClient();

  // ===== visibility / state
  final isLoading = false.obs;
  final error = RxnString();

  // data dari server
  final poinList = <PoinModel>[].obs;

  // (Opsional) total dari SP /check
  final totalPoint = 0.obs;

  // filter UI (query & bulan)
  final query = ''.obs; // keyword
  final selectedMonth = RxnInt(); // 1..12, null = semua bulan

  // state untuk menampilkan/menyembunyikan filter row
  final showFilters = false.obs;

  final timeRange = TimeRange.all.obs; // filter waktu
  final directionFilter = RxnString(); // '+', '-', null = semua

  void setTimeRange(TimeRange r) => timeRange.value = r;
  void setDirection(String? d) => directionFilter.value = d;
  void toggleFilters() => showFilters.toggle();

  int? _customerId;
  var isTotalHidden = true.obs; // header total poin
  var isListHidden = true.obs; // poin per item di list

  // API base
  static const _apiBase = '${AppConstants.apiUrl}';

  // race guard untuk fetchHistory (karena debounce)
  String? _lastReqKey;

  @override
  void onInit() {
    super.onInit();
    _bootstrap();

    // Auto refetch bila filter berubah (debounce untuk query)
    debounce<String>(
      query,
      (_) => _refetch(),
      time: const Duration(milliseconds: 400),
    );
    ever<int?>(selectedMonth, (_) => _refetch());
  }

  Future<void> _bootstrap() async {
    await _loadCustomerId();
    await fetchHistory(); // awal tanpa filter
    await fetchTotal(); // opsional: total akurat dari SP
  }

  Future<void> _refetch() async {
    await fetchHistory(
      month: selectedMonth.value,
      q: query.value.trim().isEmpty ? null : query.value.trim(),
    );
    await fetchTotal(); // opsional
  }

  Future<void> _loadCustomerId() async {
    final sp = await SharedPreferences.getInstance();
    final idStr = sp.getString('ID_CUST');
    _customerId = (idStr != null) ? int.tryParse(idStr) : null;
  }

  /// GET /api/Points/history
  Future<void> fetchHistory({
    int? month,
    int? year,
    String? q,
    int page = 1,
    int pageSize = 100,
  }) async {
    error.value = null;
    isLoading.value = true;

    // buat kunci request, supaya balasan lama bisa diabaikan
    final reqKey = DateTime.now().microsecondsSinceEpoch.toString();
    _lastReqKey = reqKey;

    try {
      if (_customerId == null) {
        throw Exception('ID_CUST tidak ditemukan. Silakan login ulang.');
      }

      final params = <String, String>{
        'customerId': _customerId.toString(),
        'page': page.toString(),
        'pageSize': pageSize.toString(),
      };
      if (month != null) params['month'] = month.toString();
      if (year != null) params['year'] = year.toString();
      if (q != null && q.isNotEmpty) params['q'] = q;

      final qs = Uri(queryParameters: params).query;
      final url = '$_apiBase/Points/history?$qs';

      final resp = await _api.get(url); // <-- auto auth & refresh

      // stale response? abaikan
      if (_lastReqKey != reqKey) return;

      if (resp.statusCode != 200) {
        throw Exception('HTTP ${resp.statusCode}');
      }

      final jsonMap = jsonDecode(resp.body) as Map<String, dynamic>;
      if (jsonMap['success'] != true) {
        throw Exception(
          jsonMap['message']?.toString() ?? 'Gagal mengambil riwayat',
        );
      }

      final data = jsonMap['data'] as Map<String, dynamic>;
      final items =
          (data['items'] as List?)?.cast<Map<String, dynamic>>() ?? const [];

      final list = items.map((e) {
        return PoinModel(
          id: e['id'] as int,
          poin: e['poin'] as int,
          keterangan: (e['keterangan'] ?? '') as String,
          statusPPOB: (e['statusPPOB'] ?? '') as String,
          tanggal: DateTime.parse(e['tanggal'] as String),
          direction: (e['direction'] ?? '+') as String,
        );
      }).toList();

      poinList.assignAll(list);
    } catch (e) {
      error.value = e.toString();
      poinList.clear();
    } finally {
      isLoading.value = false;
    }
  }

  /// (Opsional) GET /api/Points/check/{customerId}
  Future<void> fetchTotal() async {
    try {
      if (_customerId == null) return;

      final resp = await _api.get('$_apiBase/Points/check/${_customerId!}');
      if (resp.statusCode != 200) return;

      final jsonMap = jsonDecode(resp.body) as Map<String, dynamic>;
      if (jsonMap['success'] == true) {
        final data = jsonMap['data'] as Map<String, dynamic>;
        final p = data['point'] ?? data['Point'] ?? 0;
        totalPoint.value = (p is int) ? p : int.tryParse(p.toString()) ?? 0;
      }
    } catch (_) {
      // diamkan saja; UI masih bisa pakai komputasi lokal
    }
  }

  // ===== Search & Filter handler dari UI =====
  void setQuery(String val) => query.value = val;
  void setMonth(int? m) => selectedMonth.value = m;

  // ====== Total poin (komputasi lokal dari list) ======
  int get pointValue {
    return poinList.fold(0, (sum, item) {
      return item.direction == '-' ? sum - item.poin : sum + item.poin;
    });
  }

  // (hapus @override karena ini bukan override getter dari parent class)
  List<PoinModel> get sortedPoinList {
    final q = query.value.trim().toLowerCase();
    final dir = directionFilter.value; // '+', '-', null

    // tanggal minimal berdasar timeRange
    DateTime? minDate;
    final now = DateTime.now();
    switch (timeRange.value) {
      case TimeRange.oneMonth:
        minDate = now.subtract(const Duration(days: 30));
        break;
      case TimeRange.threeMonths:
        minDate = now.subtract(const Duration(days: 90));
        break;
      case TimeRange.oneYear:
        minDate = now.subtract(const Duration(days: 365));
        break;
      case TimeRange.all:
        minDate = null;
        break;
    }

    final list = poinList.where((item) {
      final matchQuery = q.isEmpty
          ? true
          : item.keterangan.toLowerCase().contains(q) ||
                item.direction.contains(q);

      final matchTime = (minDate == null)
          ? true
          : item.tanggal.isAfter(minDate!);
      final matchDir = (dir == null) ? true : item.direction == dir;

      return matchQuery && matchTime && matchDir;
    }).toList();

    list.sort((a, b) => b.tanggal.compareTo(a.tanggal));
    return list;
  }

  // pull-to-refresh
  Future<void> refresh() async => _refetch();

  // format tanggal untuk header
  String formatHeaderDate(DateTime dt) =>
      DateFormat('dd MMM yyyy', 'id_ID').format(dt);

  // ====== Helpers ======
  void toggleTotalVisibility() => isTotalHidden.value = !isTotalHidden.value;
  void toggleListVisibility() => isListHidden.value = !isListHidden.value;
}
