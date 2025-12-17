// lib/features/f_catalog/screens/catalog_detail_screen.dart
import 'dart:typed_data';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:url_launcher/url_launcher_string.dart';
import '../models/catalog_model.dart';
import 'package:flutter_html/flutter_html.dart';

class CatalogDetailScreen extends StatelessWidget {
  CatalogDetailScreen({super.key})
    : item = Get.arguments as CatalogModel; // ← ambil dari arguments

  final CatalogModel item;

  Future<void> _openLink(BuildContext context) async {
    final link = item.linkProduct;
    if (link == null || link.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Link produk tidak tersedia')),
      );
      return;
    }
    final ok = await launchUrlString(
      link,
      mode: LaunchMode.externalApplication,
    );
    if (!ok) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Tidak bisa membuka tautan: $link')),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final Uint8List? bytes = item.imageBytes;
    final titleBar = item.nameProduct.toUpperCase();
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        title: Text(titleBar, style: TextStyle(color: Colors.white)),
        iconTheme: const IconThemeData(color: Colors.white),
        actions: [
          IconButton(
            tooltip: 'Buka tautan produk',
            icon: const Icon(Icons.open_in_new, color: Colors.white),
            onPressed: () => _openLink(context),
          ),
        ],
      ),
      body: ListView(
        children: [
          // gambar jangan full screen, cukup kecil
          Padding(
            padding: const EdgeInsets.all(16),
            child: Center(
              child: ClipRRect(
                borderRadius: BorderRadius.circular(12),
                child: SizedBox(
                  height: 180, // atur tinggi maksimal
                  child: bytes != null
                      ? Image.memory(
                          bytes,
                          fit: BoxFit.contain, // biar tidak kepotong
                          filterQuality: FilterQuality.medium,
                        )
                      : Container(
                          width: 180,
                          height: 180,
                          color: Colors.grey.shade100,
                          child: Icon(
                            Icons.inventory_2_outlined,
                            color: Colors.grey.shade400,
                            size: 64,
                          ),
                        ),
                ),
              ),
            ),
          ),

          // lanjut detail text
          Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // ganti blok "Deskripsi" lama kamu jadi:
                if ((item.description?.isNotEmpty ?? false)) ...[
                  const SizedBox(height: 8),
                  Container(
                    margin: const EdgeInsets.symmetric(horizontal: 16),
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: Colors.grey.shade300),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        // strip judul (opsional)
                        Container(
                          width: double.infinity,
                          padding: const EdgeInsets.symmetric(
                            horizontal: 12,
                            vertical: 8,
                          ),
                          decoration: const BoxDecoration(
                            color: Color(0xFF12429A),
                            borderRadius: BorderRadius.only(
                              topLeft: Radius.circular(8),
                              topRight: Radius.circular(8),
                            ),
                          ),
                          child: const Text(
                            'Deskripsi',
                            style: TextStyle(
                              color: Colors.white,
                              fontWeight: FontWeight.w700,
                            ),
                          ),
                        ),
                        const SizedBox(height: 10),

                        // HTML renderer
                        Html(
                          data: item.description!,
                          style: {
                            "body": Style(
                              margin: Margins.zero,
                              padding: HtmlPaddings.zero,
                            ),
                            "p": Style(
                              fontSize: FontSize(14),
                              lineHeight: LineHeight.number(1.5),
                              margin: Margins.only(bottom: 8),
                            ),
                            "strong": Style(fontWeight: FontWeight.w700),
                            "ol": Style(
                              margin: Margins.only(left: 18, bottom: 8),
                            ),
                            "ul": Style(
                              margin: Margins.only(left: 18, bottom: 8),
                            ),
                            "li": Style(
                              fontSize: FontSize(14),
                              lineHeight: LineHeight.number(1.5),
                              margin: Margins.only(bottom: 6),
                            ),
                          },
                          onLinkTap: (url, _, __) {
                            if (url != null)
                              launchUrlString(
                                url,
                                mode: LaunchMode.externalApplication,
                              );
                          },
                        ),
                      ],
                    ),
                  ),
                ],
              ],
            ),
          ),
        ],
      ),
    );
  }

  // helper di dalam CatalogDetailScreen
  Map<String, String> _parseSections(String? raw) {
    if (raw == null || raw.isEmpty) return {};
    final sections = <String, String>{};

    final regex = RegExp(
      r'(?=Deskripsi:|Keunggulan:|Cara Penggunaan:|Spesifikasi:)',
      caseSensitive: false,
    );

    final parts = raw.split(regex);
    for (var part in parts) {
      final lines = part.trim().split('\n');
      if (lines.isEmpty) continue;

      final headerLine = lines.first;
      final header = headerLine.split(':').first.trim();
      final content = headerLine.contains(':')
          ? (headerLine.split(':').skip(1).join(':').trim() +
                '\n' +
                lines.skip(1).join('\n'))
          : lines.skip(1).join('\n');

      if (header.isNotEmpty && content.trim().isNotEmpty) {
        sections[header] = content.trim();
      }
    }
    return sections;
  }
}
