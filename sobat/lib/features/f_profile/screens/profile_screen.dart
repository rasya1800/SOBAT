import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:sobat/features/f_profile/models/profile_region_model.dart';
import '../controllers/profile_controller.dart';
import 'package:dropdown_search/dropdown_search.dart';

class ProfileScreen extends GetView<ProfileController> {
  const ProfileScreen({super.key});

  static final GlobalKey<FormState> _formKey = GlobalKey<FormState>();
  // ⬇️ pindah ke level kelas
  @override
  Widget build(BuildContext context) {
    final formKey = GlobalKey<FormState>();
    return Scaffold(
      backgroundColor: const Color(0xFFF6F7FB),
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        title: const Text(
          'PROFIL SAYA',
          style: TextStyle(
            color: Colors.white,
            fontSize: 25,
            fontWeight: FontWeight.bold,
          ),
        ),
        iconTheme: const IconThemeData(color: Colors.white),
        elevation: 0,
      ),
      body: Obx(() {
        if (controller.isLoading.value) {
          return const Center(child: CircularProgressIndicator());
        }
        if (controller.error.value != null) {
          return _ErrorState(
            message: controller.error.value!,
            onRetry: () =>
                controller.fetchProfile(controller.profile.value?.idCust ?? 0),
          );
        }

        return SafeArea(
          child: SingleChildScrollView(
            padding: const EdgeInsets.fromLTRB(
              16,
              16,
              16,
              100,
            ), // ekstra space bawah utk sticky button
            child: Form(
              key: _formKey, // ✅ pakai field
              autovalidateMode: AutovalidateMode.onUserInteraction,
              child: Column(
                children: [
                  SectionCard(
                    icon: Icons.person_rounded,
                    title: 'Informasi Pribadi',
                    initialExpanded: false, // <- mulai dalam kondisi collapse
                    children: [
                      _input(
                        controller.namaC,
                        'Nama Lengkap',
                        TextInputType.name,
                        prefix: const Icon(Icons.badge_outlined),
                        validator: (v) => (v == null || v.trim().isEmpty)
                            ? 'Wajib diisi'
                            : null,
                      ),
                      _dropdownText(
                        label: 'Jenis Kelamin',
                        value: controller.jenisKelaminC.value,
                        items: const ['Laki-laki', 'Perempuan'],
                        onChanged: (v) => controller.jenisKelaminC.value = v,
                        prefix: const Icon(Icons.wc_outlined),
                        validator: (v) => (v == null) ? 'Wajib pilih' : null,
                      ),
                      _twoCols(
                        _input(
                          controller.tempatLahirC,
                          'Tempat Lahir',
                          TextInputType.text,
                          prefix: const Icon(Icons.location_on_outlined),
                          validator: (v) => (v == null || v.trim().isEmpty)
                              ? 'Wajib diisi'
                              : null,
                        ),
                        _dateField(
                          context,
                          prefix: const Icon(Icons.cake_outlined),
                          validator: (_) =>
                              controller.tanggalLahirC.value == null
                              ? 'Wajib pilih'
                              : null,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),

                  SectionCard(
                    icon: Icons.contact_mail_outlined,
                    title: 'Kontak',
                    initialExpanded: false, // <- mulai dalam kondisi collapse
                    children: [
                      _input(
                        controller.emailC,
                        'Email',
                        TextInputType.emailAddress,
                        prefix: const Icon(Icons.email_outlined),
                        validator: (v) => (v == null || v.trim().isEmpty)
                            ? 'Wajib diisi'
                            : null,
                      ),
                      _input(
                        controller.alamatC,
                        'Alamat Domisili',
                        TextInputType.streetAddress,
                        maxLines: 3,
                        prefix: const Icon(Icons.home_outlined),
                        validator: (v) => (v == null || v.trim().isEmpty)
                            ? 'Wajib diisi'
                            : null,
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),

                  SectionCard(
                    icon: Icons.map_outlined,
                    title: 'Wilayah',
                    initialExpanded: false, // <- mulai dalam kondisi collapse
                    children: [
                      // PROVINSI
                      Obx(() {
                        return _regionSearch<RegionItem>(
                          label: 'Provinsi',
                          items: controller.provinsiList,
                          selected: controller.selectedProvinsi.value,
                          enabled: true,
                          itemLabel: (e) => e.name,
                          prefix: const Icon(Icons.public_outlined),
                          onChanged: (val) => controller.selectProvinsi(val),
                          validator: (v) => v == null ? 'Wajib pilih' : null,
                        );
                      }),

                      // KOTA/KAB
                      Obx(() {
                        final enabled =
                            controller.selectedProvinsi.value != null;
                        return _regionSearch<RegionItem>(
                          label: 'Kota/Kabupaten',
                          items: controller.kotaList,
                          selected: controller.selectedKota.value,
                          enabled: enabled,
                          itemLabel: (e) => e.name,
                          prefix: const Icon(Icons.location_city_outlined),
                          onChanged: (val) => controller.selectKota(val),
                          validator: (v) => v == null ? 'Wajib pilih' : null,
                        );
                      }),

                      // KECAMATAN
                      Obx(() {
                        final enabled = controller.selectedKota.value != null;
                        return _regionSearch<RegionItem>(
                          label: 'Kecamatan',
                          items: controller.kecamatanList,
                          selected: controller.selectedKecamatan.value,
                          enabled: enabled,
                          itemLabel: (e) => e.name,
                          prefix: const Icon(Icons.apartment_outlined),
                          onChanged: (val) => controller.selectKecamatan(val),
                          validator: (v) => v == null ? 'Wajib pilih' : null,
                        );
                      }),

                      // KELURAHAN
                      Obx(() {
                        final enabled =
                            controller.selectedKecamatan.value != null;
                        return _regionSearch<RegionItem>(
                          label: 'Kelurahan',
                          items: controller.kelurahanList,
                          selected: controller.selectedKelurahan.value,
                          enabled: enabled,
                          itemLabel: (e) => e.name,
                          prefix: const Icon(Icons.home_work_outlined),
                          onChanged: (val) => controller.selectKelurahan(val),
                          validator: (v) => v == null ? 'Wajib pilih' : null,
                        );
                      }),

                      // KODE POS
                      Obx(() {
                        final loading = controller.isLoadingKodepos.value;
                        final kelSelected =
                            controller.selectedKelurahan.value != null;
                        final selected =
                            controller.selectedKodePos.value.isEmpty
                            ? null
                            : controller.selectedKodePos.value;

                        return _kodePosSearch(
                          label: 'Kode Pos',
                          items: controller.kodeposList,
                          selected: selected,
                          enabled: kelSelected,
                          loading: loading,
                          prefix: const Icon(Icons.markunread_mailbox_outlined),
                          onChanged: (v) {
                            controller.selectedKodePos.value = v ?? '';
                            controller.kodePosC.text =
                                controller.selectedKodePos.value;
                          },
                          validator: (v) =>
                              (v == null || v.isEmpty) ? 'Wajib pilih' : null,
                        );
                      }),
                    ],
                  ),
                ],
              ),
            ),
          ),
        );
      }),

      // Sticky Save Bar
      bottomNavigationBar: Obx(() {
        return SafeArea(
          top: false,
          child: Container(
            padding: const EdgeInsets.fromLTRB(16, 10, 16, 16),
            decoration: BoxDecoration(
              color: Colors.white,
              boxShadow: [
                BoxShadow(
                  color: Colors.black.withOpacity(0.06),
                  blurRadius: 12,
                  offset: const Offset(0, -4),
                ),
              ],
            ),
            child: SizedBox(
              width: double.infinity,
              child: ElevatedButton.icon(
                onPressed: controller.saving.value
                    ? null
                    : () {
                        if (_formKey.currentState?.validate() ?? false) {
                          controller.save();
                        }
                      },
                icon: controller.saving.value
                    ? const SizedBox(
                        width: 18,
                        height: 18,
                        child: CircularProgressIndicator(
                          color: Colors.white,
                          strokeWidth: 2,
                        ),
                      )
                    : const Icon(Icons.save_outlined),
                label: Text(
                  controller.saving.value ? 'Menyimpan…' : 'Simpan',
                  style: const TextStyle(
                    color: Colors.white,
                    fontWeight: FontWeight.w600,
                  ),
                ),
                style: ElevatedButton.styleFrom(
                  backgroundColor: const Color(0xFF12429A),
                  padding: const EdgeInsets.symmetric(vertical: 14),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14),
                  ),
                  elevation: 0,
                ),
              ),
            ),
          ),
        );
      }),
    );
  }

  // ---------- Widgets kecil ----------

  static String _fmtDate(DateTime d) =>
      '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

  Widget _input(
    TextEditingController c,
    String label,
    TextInputType kt, {
    int maxLines = 1,
    String? Function(String?)? validator,
    Widget? prefix,
  }) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: TextFormField(
        controller: c,
        keyboardType: kt,
        maxLines: maxLines,
        validator: validator,
        decoration: _decoration(label, prefix: prefix),
      ),
    );
  }

  Widget _dateField(
    BuildContext context, {
    String? Function(String?)? validator,
    Widget? prefix,
  }) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: TextFormField(
        readOnly: true,
        validator: validator,
        controller: TextEditingController(
          text: controller.tanggalLahirC.value == null
              ? ''
              : _fmtDate(controller.tanggalLahirC.value!),
        ),
        onTap: () async {
          final picked = await showDatePicker(
            context: context,
            initialDate: controller.tanggalLahirC.value ?? DateTime(2000, 1, 1),
            firstDate: DateTime(1900),
            lastDate: DateTime.now(),
          );
          if (picked != null) controller.tanggalLahirC.value = picked;
        },
        decoration: _decoration('Tanggal Lahir', prefix: prefix),
      ),
    );
  }

  InputDecoration _decoration(String label, {Widget? prefix}) {
    return InputDecoration(
      labelText: label,
      prefixIcon: prefix,
      filled: true,
      fillColor: Colors.white,
      border: OutlineInputBorder(borderRadius: BorderRadius.circular(14)),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: BorderSide(color: Colors.grey.shade300),
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: Color(0xFF12429A), width: 1.4),
      ),
      errorBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: Colors.redAccent),
      ),
      contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
    );
  }

  Widget _dropdownText({
    required String label,
    required String? value,
    required List<String> items,
    required ValueChanged<String?> onChanged,
    required String? Function(String?) validator,
    Widget? prefix,
  }) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: DropdownButtonFormField<String>(
        value: value,
        validator: validator,
        items: items
            .map((e) => DropdownMenuItem(value: e, child: Text(e)))
            .toList(),
        onChanged: onChanged,
        decoration: _decoration(label, prefix: prefix),
      ),
    );
  }

  Widget _twoCols(Widget left, Widget right) {
    return LayoutBuilder(
      builder: (context, c) {
        if (c.maxWidth < 640) return Column(children: [left, right]);
        return Row(
          children: [
            Expanded(child: left),
            const SizedBox(width: 12),
            Expanded(child: right),
          ],
        );
      },
    );
  }
}

// ------- Error State -------

class _ErrorState extends StatelessWidget {
  const _ErrorState({required this.message, required this.onRetry});
  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.error_outline, size: 48, color: Colors.red),
            const SizedBox(height: 8),
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 12),
            OutlinedButton.icon(
              onPressed: onRetry,
              icon: const Icon(Icons.refresh),
              label: const Text('Coba lagi'),
            ),
          ],
        ),
      ),
    );
  }
}

// ------- DropdownSearch helpers -------

Widget _regionSearch<T>({
  required String label,
  required List<T> items,
  required T? selected,
  required void Function(T?) onChanged,
  required bool enabled,
  required String Function(T) itemLabel,
  String? Function(T?)? validator,
  Widget? prefix,
}) {
  return Padding(
    padding: const EdgeInsets.only(bottom: 12),
    child: DropdownSearch<T>(
      enabled: enabled,
      selectedItem: selected,
      items: items,
      itemAsString: (obj) => itemLabel(obj as T),
      compareFn: (a, b) => itemLabel(a) == itemLabel(b),
      validator: validator,
      clearButtonProps: const ClearButtonProps(isVisible: true),
      popupProps: PopupProps.menu(
        showSearchBox: true,
        constraints: const BoxConstraints(maxHeight: 420),
        searchFieldProps: const TextFieldProps(
          decoration: InputDecoration(
            hintText: 'Cari…',
            contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 10),
            border: OutlineInputBorder(),
          ),
        ),
      ),
      dropdownDecoratorProps: DropDownDecoratorProps(
        dropdownSearchDecoration: InputDecoration(
          labelText: label,
          prefixIcon: prefix,
          border: OutlineInputBorder(borderRadius: BorderRadius.circular(14)),
          filled: true,
          fillColor: Colors.white,
          contentPadding: const EdgeInsets.symmetric(
            horizontal: 12,
            vertical: 10,
          ),
        ),
      ),
      onChanged: onChanged,
    ),
  );
}

Widget _kodePosSearch({
  required String label,
  required List<String> items,
  required String? selected,
  required void Function(String?) onChanged,
  required bool enabled,
  required bool loading,
  String? Function(String?)? validator,
  Widget? prefix,
}) {
  return Padding(
    padding: const EdgeInsets.only(bottom: 12),
    child: DropdownSearch<String>(
      enabled: enabled,
      selectedItem: selected,
      items: items,
      validator: validator,
      clearButtonProps: const ClearButtonProps(isVisible: true),
      popupProps: PopupProps.menu(
        showSearchBox: true,
        constraints: const BoxConstraints(maxHeight: 420),
        searchFieldProps: const TextFieldProps(
          decoration: InputDecoration(
            hintText: 'Cari kode pos…',
            contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 10),
            border: OutlineInputBorder(),
          ),
        ),
      ),
      dropdownDecoratorProps: DropDownDecoratorProps(
        dropdownSearchDecoration: InputDecoration(
          labelText: label,
          prefixIcon: prefix,
          helperText: enabled ? null : 'Pilih kelurahan terlebih dahulu',
          border: OutlineInputBorder(borderRadius: BorderRadius.circular(14)),
          filled: true,
          fillColor: Colors.white,
          contentPadding: const EdgeInsets.symmetric(
            horizontal: 12,
            vertical: 10,
          ),
          suffixIcon: loading
              ? const Padding(
                  padding: EdgeInsets.all(10),
                  child: SizedBox(
                    width: 18,
                    height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  ),
                )
              : null,
        ),
      ),
      onChanged: onChanged,
    ),
  );
}

// ------- Section Card (collapsible) -------
class SectionCard extends StatefulWidget {
  const SectionCard({
    super.key,
    required this.title,
    required this.children,
    this.icon,
    this.initialExpanded = true,
  });

  final String title;
  final List<Widget> children;
  final IconData? icon;
  final bool initialExpanded;

  @override
  State<SectionCard> createState() => _SectionCardState();
}

class _SectionCardState extends State<SectionCard>
    with SingleTickerProviderStateMixin {
  late bool _expanded;

  @override
  void initState() {
    super.initState();
    _expanded = widget.initialExpanded;
  }

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: Colors.grey.shade200),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withOpacity(0.04),
            blurRadius: 10,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Column(
        children: [
          // Header
          InkWell(
            borderRadius: BorderRadius.circular(16),
            onTap: () => setState(() => _expanded = !_expanded),
            child: Padding(
              padding: const EdgeInsets.fromLTRB(14, 10, 14, 10),
              child: Row(
                children: [
                  if (widget.icon != null)
                    Container(
                      decoration: BoxDecoration(
                        color: const Color(0xFF12429A).withOpacity(.08),
                        borderRadius: BorderRadius.circular(10),
                      ),
                      padding: const EdgeInsets.all(8),
                      margin: const EdgeInsets.only(right: 10),
                      child: Icon(
                        widget.icon,
                        color: const Color(0xFF12429A),
                        size: 18,
                      ),
                    ),
                  Expanded(
                    child: Text(
                      widget.title,
                      style: const TextStyle(
                        fontWeight: FontWeight.w700,
                        fontSize: 15.5,
                      ),
                    ),
                  ),
                  AnimatedRotation(
                    turns: _expanded ? 0.0 : 0.5,
                    duration: const Duration(milliseconds: 200),
                    child: const Icon(Icons.expand_more_rounded),
                  ),
                ],
              ),
            ),
          ),

          // Divider tipis
          if (_expanded)
            Divider(height: 1, thickness: 1, color: Colors.grey.shade200),

          // Body pakai AnimatedSize
          AnimatedSize(
            duration: const Duration(milliseconds: 220),
            alignment: Alignment.topCenter,
            child: _expanded
                ? Padding(
                    padding: const EdgeInsets.fromLTRB(14, 12, 14, 12),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: widget.children,
                    ),
                  )
                : const SizedBox.shrink(),
          ),
        ],
      ),
    );
  }
}
