import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/aboutus_controller.dart';
import 'package:flutter_html/flutter_html.dart';
import 'package:url_launcher/url_launcher.dart';
// Tambahkan ini di import paling atas
import 'dart:async' show unawaited;
import 'package:html/dom.dart' as dom; // ⬅️ penting

// Jika sudah pakai flutter_html, aktifkan import ini dan widget Html di bawah:
// import 'package:flutter_html/flutter_html.dart';

class AboutUsScreen extends GetView<AboutUsController> {
  const AboutUsScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        title: const Text(
          'TENTANG KAMI',
          style: TextStyle(
            color: Colors.white,
            fontSize: 25,
            fontWeight: FontWeight.bold,
          ),
        ),
        iconTheme: const IconThemeData(color: Colors.white),
        actions: [
          IconButton(
            onPressed: controller.fetchAbout,
            icon: const Icon(Icons.refresh, color: Colors.white),
            tooltip: 'Muat ulang',
          ),
        ],
      ),
      body: Obx(() {
        if (controller.isLoading.value) {
          return const Center(child: CircularProgressIndicator());
        }
        if (controller.error.value != null) {
          return Center(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const Icon(Icons.error_outline, color: Colors.red, size: 40),
                  const SizedBox(height: 8),
                  Text(
                    'Gagal memuat: ${controller.error.value}',
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 12),
                  OutlinedButton.icon(
                    onPressed: controller.fetchAbout,
                    icon: const Icon(Icons.refresh),
                    label: const Text('Coba lagi'),
                  ),
                ],
              ),
            ),
          );
        }

        final it = controller.item.value;
        if (it == null) {
          return const Center(child: Text('Belum ada data.'));
        }

        return RefreshIndicator(
          onRefresh: controller.fetchAbout,
          child: ListView(
            padding: const EdgeInsets.all(16),
            children: [
              if (it.lastUpdate != null)
                Align(
                  alignment: Alignment.centerLeft,
                  child: Chip(
                    label: Text(
                      'Update: ${it.lastUpdate}',
                      style: const TextStyle(fontSize: 12),
                    ),
                  ),
                ),
              const SizedBox(height: 8),

              // ==== Render HTML dengan flutter_html ====
              Card(
                elevation: 0,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(12),
                  side: BorderSide(color: Colors.grey.shade300),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Html(
                    data: (it.aboutDesc == null || it.aboutDesc!.isEmpty)
                        ? '<p>-</p>'
                        : it.aboutDesc!,
                    style: {
                      "body": Style(
                        fontSize: FontSize(15),
                        lineHeight: LineHeight(1.5),
                        padding: HtmlPaddings.all(0),
                        margin: Margins.zero,
                      ),
                      "p": Style(margin: Margins.only(bottom: 8)),
                      "img": Style(width: Width(100, Unit.percent)),
                      "table": Style(margin: Margins.only(bottom: 12)),
                    },
                  ),
                ),
              ),
            ],
          ),
        );
      }),
    );
  }
}
