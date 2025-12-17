import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/poin_controller.dart';
import '../../../widgets/poin_profile_bottombar.dart';
import '../../../widgets/poin_profile_button.dart';
import '/configs/app_routes.dart';

class PoinHistoryScreen extends StatelessWidget {
  final PoinController controller = Get.find<PoinController>();

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: Color(0xFF12429A),
        leading: IconButton(
          icon: Icon(Icons.arrow_back, color: Colors.white),
          onPressed: () => Get.back(), // Navigasi balik
        ),
        title: Text(
          "RIWAYAT TRANSAKSI", // 📝 Ganti sesuai kebutuhan
          style: TextStyle(
            color: Colors.white,
            fontSize: 25,
            fontWeight: FontWeight.bold,
          ),
        ),
        actions: [
          Padding(
            padding: const EdgeInsets.only(top: 8.0, right: 4.0),
            child: Row(children: [
              ],
            ),
          ),
        ],
      ),
      body: Column(
        children: [
          Container(
            color: Color(0xFF12429A),
            padding: const EdgeInsets.only(left: 16.0, top: 5.0, bottom: 12.0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  "Hallo Sobatku,\n",
                  style: TextStyle(color: Colors.white, fontSize: 12),
                ),
                Text(
                  "Total Poin",
                  style: TextStyle(
                    color: Colors.white,
                    fontSize: 15,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                SizedBox(height: 4),
                Obx(
                  () => Row(
                    children: [
                      Text(
                        '${controller.totalPoint}',
                        style: TextStyle(
                          color: Colors.white,
                          fontSize: 30,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      SizedBox(width: 10),
                    ],
                  ),
                ),
              ],
            ),
          ),

          //Search
          Padding(
            padding: const EdgeInsets.symmetric(
              horizontal: 12.0,
              vertical: 8.0,
            ),
            //UNTUK SEARCH DAN FILTER
            child: Row(children: [
              
              ],
            ),
          ),

          //Deket listview poin
          // ================= SEARCH + FILTER =================
          Padding(
            padding: const EdgeInsets.symmetric(
              horizontal: 12.0,
              vertical: 8.0,
            ),
            child: Row(
              children: [
                // 🔎 Search
                Expanded(
                  child: TextField(
                    onChanged: controller.setQuery,
                    decoration: InputDecoration(
                      hintText: 'Cari transaksi (mis. QR, Redeem, Top up...)',
                      prefixIcon: const Icon(Icons.search),
                      filled: true,
                      fillColor: Colors.grey[200],
                      contentPadding: const EdgeInsets.symmetric(
                        horizontal: 12,
                        vertical: 10,
                      ),
                      border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide: BorderSide.none,
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: 8),

                // 🔘 Tombol Filter (di samping search)
                InkWell(
                  onTap: controller.toggleFilters,
                  borderRadius: BorderRadius.circular(12),
                  child: Container(
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: Obx(
                      () => Icon(
                        controller.showFilters.value
                            ? Icons.filter_alt_off_outlined
                            : Icons.filter_alt_outlined,
                        size: 22,
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),

          // --- ROW: Filter (muncul setelah tombol ditekan) ---
          Obx(
            () => AnimatedCrossFade(
              crossFadeState: controller.showFilters.value
                  ? CrossFadeState.showFirst
                  : CrossFadeState.showSecond,
              duration: const Duration(milliseconds: 200),
              firstChild: Padding(
                padding: const EdgeInsets.symmetric(
                  horizontal: 12.0,
                  vertical: 4.0,
                ),
                child: Row(
                  children: [
                    // 🕒 Filter Waktu
                    Obx(() {
                      final label = _timeLabel(controller.timeRange.value);
                      return _chipDropdown<String>(
                        title: 'Waktu',
                        value: label,
                        items: const [
                          'Semua',
                          '1 Bulan Terakhir',
                          '3 Bulan Terakhir',
                          '1 Tahun Terakhir',
                        ],
                        onChanged: (v) {
                          switch (v) {
                            case '1 Bulan Terakhir':
                              controller.setTimeRange(TimeRange.oneMonth);
                              break;
                            case '3 Bulan Terakhir':
                              controller.setTimeRange(TimeRange.threeMonths);
                              break;
                            case '1 Tahun Terakhir':
                              controller.setTimeRange(TimeRange.oneYear);
                              break;
                            default:
                              controller.setTimeRange(TimeRange.all);
                              break;
                          }
                        },
                      );
                    }),

                    const SizedBox(width: 8),

                    // ↕️ Filter Transaksi (+ / - / Semua)
                    Obx(() {
                      final dir =
                          controller.directionFilter.value; // '+', '-', null
                      final label = dir == null
                          ? 'Semua'
                          : (dir == '+' ? 'Masuk' : 'Keluar');
                      return _chipDropdown<String>(
                        title: 'Transaksi',
                        value: label,
                        items: const ['Semua', 'Masuk', 'Keluar'],
                        onChanged: (v) {
                          if (v == 'Masuk') {
                            controller.setDirection('+');
                          } else if (v == 'Keluar') {
                            controller.setDirection('-');
                          } else {
                            controller.setDirection(null);
                          }
                        },
                      );
                    }),
                  ],
                ),
              ),
              secondChild: const SizedBox.shrink(),
            ),
          ),

          // ================= LISTVIEW dgn HEADER TANGGAL =================
          // ganti bagian Expanded(...) jadi:
          Expanded(
            child: Obx(() {
              if (controller.isLoading.value) {
                return const Center(child: CircularProgressIndicator());
              }
              if (controller.error.value != null) {
                return RefreshIndicator(
                  onRefresh: controller.refresh,
                  child: ListView(
                    children: [
                      const SizedBox(height: 120),
                      Center(child: Text('Error: ${controller.error.value}')),
                    ],
                  ),
                );
              }

              final list = controller.sortedPoinList;
              if (list.isEmpty) {
                return RefreshIndicator(
                  onRefresh: controller.refresh,
                  child: ListView(
                    children: const [
                      SizedBox(height: 120),
                      Center(child: Text('Belum ada transaksi.')),
                    ],
                  ),
                );
              }

              String? lastHeader;
              return RefreshIndicator(
                onRefresh: controller.refresh,
                child: ListView.builder(
                  padding: const EdgeInsets.only(bottom: 12),
                  itemCount: list.length,
                  itemBuilder: (context, index) {
                    final item = list[index];
                    final header = controller.formatHeaderDate(item.tanggal);
                    final showHeader = lastHeader != header;
                    if (showHeader) lastHeader = header;

                    //data
                    final status = item.statusPPOB ?? '';
                    final bool isPending = status == 'Pending';
                    final bool isFail = status == 'Fail';
                    final bool isSukses = status == 'Sukses';

                    // bikin status dalam bahasa Indonesia
                    final String statusIndo = switch (status) {
                      'Pending' => 'Tertunda',
                      'Fail' => 'Gagal',
                      'Sukses' => 'Sukses',
                      _ => 'Tidak Diketahui', // default fallback
                    };
                    // ikon & background avatar
                    final IconData leadingIcon = isPending
                        ? Icons.hourglass_empty
                        : (isFail
                              ? Icons.close
                              : (item.direction == '+'
                                    ? Icons.add
                                    : Icons.remove));

                    final Color leadingIconColor = isFail
                        ? Colors.white
                        : Colors.white;

                    final Color avatarBg = isPending
                        ? Colors.amber
                        : (isFail
                              ? Colors.red
                              : Colors.green); // sukses => hijau

                    // warna teks (trailing & status)
                    final Color baseColor = isPending
                        ? Colors.grey
                        : (isFail
                              ? Colors.black87
                              : Colors.black87); // sukses => hijau

                    final TextStyle titleStyle = TextStyle(
                      fontWeight: FontWeight.w600,
                      color: isPending ? Colors.grey : Colors.black87,
                    );

                    final TextStyle subtitleStyle = TextStyle(
                      color: isPending ? Colors.grey : Colors.black54,
                    );

                    final TextStyle trailingBig = TextStyle(
                      fontWeight: FontWeight.bold,
                      fontSize: 20,
                      color: baseColor,
                    );

                    final TextStyle trailingSmall = TextStyle(
                      fontWeight: FontWeight.bold,
                      fontSize: 12,
                      color: baseColor,
                    );

                    return Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        if (showHeader)
                          Padding(
                            padding: const EdgeInsets.fromLTRB(16, 12, 16, 6),
                            child: Text(
                              header,
                              style: const TextStyle(
                                fontWeight: FontWeight.bold,
                                color: Colors.black54,
                              ),
                            ),
                          ),
                        Card(
                          margin: const EdgeInsets.symmetric(
                            horizontal: 16,
                            vertical: 6,
                          ),
                          elevation: 0.5,
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(12),
                          ),
                          child: ListTile(
                            leading: CircleAvatar(
                              backgroundColor: avatarBg,
                              child: Icon(leadingIcon, color: leadingIconColor),
                            ),
                            title: Text(item.keterangan, style: titleStyle),
                            subtitle: Text(
                              'Transaksi ${item.direction == '+' ? 'penambahan' : 'pengurangan'} poin\n'
                              'Waktu: ${controller.formatHeaderDate(item.tanggal)}',
                              style: subtitleStyle,
                            ),
                            trailing: Column(
                              mainAxisAlignment: MainAxisAlignment.center,
                              crossAxisAlignment: CrossAxisAlignment.end,
                              children: [
                                Text(
                                  '${item.direction == '+' ? '+' : '-'} ${item.poin}',
                                  style: trailingBig,
                                ),
                                Text(statusIndo, style: trailingSmall),
                              ],
                            ),
                          ),
                        ),
                      ],
                    );
                  },
                ),
              );
            }),
          ),
        ],
      ),
    );
  }

  String _timeLabel(TimeRange r) {
    switch (r) {
      case TimeRange.oneMonth:
        return '1 Bulan Terakhir';
      case TimeRange.threeMonths:
        return '3 Bulan Terakhir';
      case TimeRange.oneYear:
        return '1 Tahun Terakhir';
      case TimeRange.all:
        return 'Semua';
    }
  }

  Widget _chipDropdown<T>({
    required String title, // ganti dari 'label' -> 'title'
    required T value,
    required List<T> items,
    required ValueChanged<T?> onChanged,
  }) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
      decoration: BoxDecoration(
        color: Colors.grey[200],
        borderRadius: BorderRadius.circular(12),
      ),
      child: DropdownButtonHideUnderline(
        child: DropdownButton<T>(
          isDense: true,
          value: value,
          // builder untuk tampilan terpilih (selalu “title: value”)
          selectedItemBuilder: (context) {
            return items.map((e) {
              return Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(
                    '$title: ',
                    style: const TextStyle(color: Colors.black54),
                  ),
                  Text(
                    e.toString(),
                    style: const TextStyle(fontWeight: FontWeight.w600),
                  ),
                ],
              );
            }).toList();
          },
          // item popup
          items: items
              .map(
                (e) => DropdownMenuItem<T>(value: e, child: Text(e.toString())),
              )
              .toList(),
          onChanged: onChanged,
          icon: const Icon(Icons.arrow_drop_down),
        ),
      ),
    );
  }
}
