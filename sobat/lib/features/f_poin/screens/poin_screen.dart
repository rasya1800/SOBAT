import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/poin_controller.dart';
import '../../../widgets/poin_profile_bottombar.dart';
import '../../../widgets/poin_profile_button.dart';
import '/configs/app_routes.dart';

class PoinScreen extends StatelessWidget {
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
          "POIN SOBATKU", // 📝 Ganti sesuai kebutuhan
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
            padding: const EdgeInsets.only(left: 16.0, top: 10.0, bottom: 12.0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  "Hallo Sobatku,",
                  style: TextStyle(
                    color: Colors.white,
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                Text(
                  "Ini jumlah total poin kamu.",
                  style: TextStyle(color: Colors.white, fontSize: 15),
                ),
                SizedBox(height: 15),

                Text(
                  "Total Poin",
                  style: TextStyle(
                    color: Colors.white,
                    fontSize: 20,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                SizedBox(height: 4),
                Obx(
                  () => Row(
                    children: [
                      Text(
                        controller.isTotalHidden.value
                            ? '***'
                            : '${controller.totalPoint}',
                        style: TextStyle(
                          color: Colors.white,
                          fontSize: 30,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      SizedBox(width: 10),
                      GestureDetector(
                        onTap: controller.toggleTotalVisibility,
                        child: Icon(
                          controller.isTotalHidden.value
                              ? Icons.visibility_off
                              : Icons.visibility,
                          color: Colors.white,
                        ),
                      ),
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
            child: Row(
              children: [
                Expanded(
                  child: poinbutton(Icons.add, "Tambah Poin", () {
                    Get.toNamed(AppRoutes.VOUCHER);
                  }),
                ),
                const SizedBox(width: 8), // jarak antar tombol
                Expanded(
                  child: poinbutton(Icons.card_giftcard, "Tukar Poin", () {
                    Get.toNamed(AppRoutes.AUTHREGISTER);
                  }),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: poinbutton(Icons.history, "Riwayat", () {
                    Get.toNamed(AppRoutes.POINHISTORY);
                  }),
                ),
              ],
            ),
          ),

          //Deket listview poin
          Expanded(
            child: Obx(
              () => ListView.builder(
                itemCount: controller.sortedPoinList.length,
                itemBuilder: (context, index) {
                  final poin = controller.sortedPoinList[index];

                  //data
                  final status = poin.statusPPOB ?? '';
                  final bool isPending = status == 'Pending';
                  final bool isFail = status == 'Fail';
                  final bool isSukses = status == 'Sukses';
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
                            : (poin.direction == '+'
                                  ? Icons.add
                                  : Icons.remove));

                  final Color leadingIconColor = isFail
                      ? Colors.white
                      : Colors.white;

                  final Color avatarBg = isPending
                      ? Colors.amber
                      : (isFail ? Colors.red : Colors.green); // sukses => hijau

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
                          title: Text(poin.keterangan, style: titleStyle),
                          subtitle: Text(
                            'Transaksi ${poin.direction == '+' ? 'penambahan' : 'pengurangan'} poin\n'
                            'Waktu: ${controller.formatHeaderDate(poin.tanggal)}',
                            style: subtitleStyle,
                          ),
                          trailing: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            crossAxisAlignment: CrossAxisAlignment.end,
                            children: [
                              Text(
                                '${poin.direction == '+' ? '+' : '-'} ${poin.poin}',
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
            ),
          ),
        ],
      ),
      bottomNavigationBar: PoinProfileBottombar(
        onUpload: () {
          Get.toNamed(AppRoutes.POINHISTORY);
        },
      ),
    );
  }
}
