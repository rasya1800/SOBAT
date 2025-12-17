import 'dart:typed_data';
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/catalog_controller.dart';
import 'package:flutter_html/flutter_html.dart';

class CatalogScreen extends GetView<CatalogController> {
  const CatalogScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back, color: Colors.white),
          onPressed: Get.back,
        ),
        title: const Text(
          'KATALOG PRODUK',
          style: TextStyle(
            color: Colors.white,
            fontSize: 20,
            fontWeight: FontWeight.bold,
          ),
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.open_in_new, color: Colors.white),
            onPressed: controller.openInBrowser,
          ),
          IconButton(
            icon: const Icon(Icons.refresh, color: Colors.white),
            onPressed: controller.reload,
          ),
        ],
      ),
      body: Column(
        children: [
          // search
          Padding(
            padding: const EdgeInsets.all(12),
            child: TextField(
              onChanged: controller.setQuery,
              decoration: InputDecoration(
                hintText: 'Cari produk…',
                prefixIcon: const Icon(Icons.search),
                filled: true,
                fillColor: Colors.grey[200],
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(12),
                  borderSide: BorderSide.none,
                ),
              ),
            ),
          ),

          // progress
          Obx(() {
            final p = controller.progress.value;
            return p > 0 && p < 1
                ? LinearProgressIndicator(value: p)
                : const SizedBox.shrink();
          }),

          // list
          // === GRID ala e-commerce ===
          Expanded(
            child: Obx(() {
              if (controller.isLoading.value && controller.products.isEmpty) {
                return const Center(child: CircularProgressIndicator());
              }

              final items = controller.filteredItems; // List<CatalogModel>
              if (items.isEmpty) {
                return const Center(child: Text('Tidak ada produk'));
              }

              return LayoutBuilder(
                builder: (context, constraints) {
                  // responsif: tentukan kolom
                  int crossAxisCount;
                  if (constraints.maxWidth >= 1000) {
                    crossAxisCount = 5;
                  } else if (constraints.maxWidth >= 800) {
                    crossAxisCount = 4;
                  } else if (constraints.maxWidth >= 600) {
                    crossAxisCount = 3;
                  } else {
                    crossAxisCount = 2;
                  }

                  const spacing = 12.0;
                  // aspect ratio kartu: lebar : tinggi
                  // (gambar rasio 1:1 di atas + judul)
                  final childAspectRatio = 0.72;

                  return RefreshIndicator(
                    onRefresh: controller.reload,
                    child: GridView.builder(
                      padding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
                      itemCount: items.length,
                      gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                        crossAxisCount: crossAxisCount,
                        crossAxisSpacing: spacing,
                        mainAxisSpacing: spacing,
                        childAspectRatio: childAspectRatio,
                      ),
                      itemBuilder: (_, i) {
                        final it = items[i];
                        final bytes = it.imageBytes;

                        return InkWell(
                          onTap: () => controller.openItem(it),
                          borderRadius: BorderRadius.circular(14),
                          child: Container(
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(14),
                              border: Border.all(color: Colors.grey.shade200),
                              boxShadow: [
                                BoxShadow(
                                  color: Colors.black.withOpacity(0.04),
                                  blurRadius: 8,
                                  offset: const Offset(0, 4),
                                ),
                              ],
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.stretch,
                              children: [
                                // TITLE STRIP
                                Container(
                                  width: double.infinity,
                                  padding: const EdgeInsets.symmetric(
                                    horizontal: 8,
                                    vertical: 6,
                                  ),
                                  decoration: const BoxDecoration(
                                    color: Color(0xFF12429A),
                                    borderRadius: BorderRadius.only(
                                      topLeft: Radius.circular(14),
                                      topRight: Radius.circular(14),
                                    ),
                                  ),
                                  child: Text(
                                    it.nameProduct,
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      color: Colors.white,
                                      fontWeight: FontWeight.w700,
                                      fontSize: 13,
                                    ),
                                  ),
                                ),

                                // GAMBAR fleksibel (mengambil sisa tinggi)
                                Expanded(
                                  child: ClipRRect(
                                    borderRadius: const BorderRadius.only(
                                      bottomLeft: Radius.circular(
                                        0,
                                      ), // biar sudut bawah gambar rapi
                                      bottomRight: Radius.circular(0),
                                    ),
                                    child: (bytes != null)
                                        ? Image.memory(
                                            bytes,
                                            fit: BoxFit.cover, // isi penuh area
                                            filterQuality: FilterQuality.medium,
                                          )
                                        : Container(
                                            color: Colors.grey.shade100,
                                            alignment: Alignment.center,
                                            child: Icon(
                                              Icons.inventory_2_outlined,
                                              color: Colors.grey.shade400,
                                              size: 40,
                                            ),
                                          ),
                                  ),
                                ),

                                // DESKRIPSI (ringkas) — batasi 1-2 baris
                                if ((it.description?.isNotEmpty ?? false))
                                  Padding(
                                    padding: const EdgeInsets.fromLTRB(
                                      10,
                                      8,
                                      10,
                                      10,
                                    ),
                                    child: ClipRect(
                                      child: SizedBox(
                                        height: 36, // ~2 baris; sesuaikan
                                        child: SingleChildScrollView(
                                          physics:
                                              const NeverScrollableScrollPhysics(),
                                          child: Html(
                                            data: it.description!,
                                            style: {
                                              "body": Style(
                                                margin: Margins.zero,
                                                padding: HtmlPaddings.zero,
                                                fontSize: FontSize(12),
                                                lineHeight: LineHeight.number(
                                                  1.2,
                                                ),
                                                color: Colors.grey.shade700,
                                              ),
                                              "p": Style(
                                                margin: Margins.only(bottom: 4),
                                              ),
                                              "ul": Style(
                                                margin: Margins.only(
                                                  left: 14,
                                                  bottom: 4,
                                                ),
                                              ),
                                              "ol": Style(
                                                margin: Margins.only(
                                                  left: 14,
                                                  bottom: 4,
                                                ),
                                              ),
                                              "li": Style(
                                                margin: Margins.only(bottom: 2),
                                              ),
                                              "strong": Style(
                                                fontWeight: FontWeight.w700,
                                              ),
                                            },
                                          ),
                                        ),
                                      ),
                                    ),
                                  ),
                              ],
                            ),
                          ),
                        );
                      },
                    ),
                  );
                },
              );
            }),
          ),
        ],
      ),
    );
  }
}
