// features/f_auth/screens/auth_register_screen.dart
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';
import 'package:sobat/features/f_auth/controllers/auth_register_controller.dart';
import '/configs/app_routes.dart';

class AuthRegisterScreen extends GetView<AuthRegisterController> {
  AuthRegisterScreen({super.key});

  final _formKey = GlobalKey<FormState>();
  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        Positioned.fill(
          child: Image.asset('assets/bg_main.png', fit: BoxFit.fill),
        ),
        Scaffold(
          appBar: AppBar(
            backgroundColor: Colors.transparent,
            toolbarHeight: 120,
            leading: IconButton(
              icon: const Icon(Icons.arrow_back, color: Colors.white),
              onPressed: () => Get.back(),
            ),
            title: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3.0),
              child: Image.asset('assets/logo.png', height: 80),
            ),
          ),
          backgroundColor: Colors.transparent,
          body: SafeArea(
            child: SingleChildScrollView(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Form(
                // <— bungkus dengan Form
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Container(
                      width: double.infinity,
                      margin: const EdgeInsets.symmetric(vertical: 16),
                      padding: const EdgeInsets.all(16),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(8),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black12,
                            blurRadius: 4,
                            offset: Offset(0, 2),
                          ),
                        ],
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          // header
                          Container(
                            width: double.infinity,
                            padding: const EdgeInsets.symmetric(
                              vertical: 8,
                              horizontal: 12,
                            ),
                            decoration: BoxDecoration(
                              color: const Color(0xFF0D0C49),
                              borderRadius: BorderRadius.circular(8),
                              boxShadow: [
                                BoxShadow(
                                  color: Colors.black12,
                                  blurRadius: 4,
                                  offset: Offset(0, 2),
                                ),
                              ],
                            ),
                            child: const Text(
                              'Selamat Datang',
                              style: TextStyle(
                                fontSize: 18,
                                fontWeight: FontWeight.bold,
                                color: Colors.white,
                              ),
                            ),
                          ),
                          const SizedBox(height: 8),
                          const Text(
                            'Silakan lengkapi profil anda.',
                            style: TextStyle(
                              fontSize: 14,
                              color: Colors.black87,
                            ),
                          ),
                          const SizedBox(height: 16),

                          // No HP
                          Row(
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 12,
                                  vertical: 14,
                                ),
                                decoration: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: const Text(
                                  '+62',
                                  style: TextStyle(fontWeight: FontWeight.bold),
                                ),
                              ),
                              const SizedBox(width: 8),
                              Expanded(
                                child: SizedBox(
                                  height: 40,
                                  child: TextFormField(
                                    controller: controller.phoneC,
                                    keyboardType: TextInputType.phone,
                                    decoration: InputDecoration(
                                      labelText: "Phone Number *",
                                      labelStyle: const TextStyle(fontSize: 12),
                                      hintText: '8212345678',
                                      filled: true,
                                      fillColor: Colors.grey[200],
                                      border: const OutlineInputBorder(),
                                      contentPadding:
                                          const EdgeInsets.symmetric(
                                            vertical: 14,
                                            horizontal: 12,
                                          ),
                                    ),
                                  ),
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 15),

                          // PIN
                          // PIN
                          Obx(() {
                            final match = controller.pinMatch.value;
                            return TextFormField(
                              controller: controller.pinC,
                              keyboardType: TextInputType.number,
                              inputFormatters: [
                                FilteringTextInputFormatter.digitsOnly,
                                LengthLimitingTextInputFormatter(6),
                              ],
                              obscureText: true,
                              obscuringCharacter: '*',
                              style: const TextStyle(fontSize: 12),
                              onChanged: controller.onPinChanged,
                              decoration: InputDecoration(
                                labelText: 'PIN *',
                                labelStyle: const TextStyle(fontSize: 12),
                                filled: true,
                                fillColor: Colors.white,
                                border: const OutlineInputBorder(),
                                contentPadding: const EdgeInsets.symmetric(
                                  vertical: 14,
                                  horizontal: 12,
                                ),
                                errorText: controller.pinErr.value,
                                suffixIcon: (controller.pinC.text.isEmpty)
                                    ? null
                                    : Icon(
                                        match
                                            ? Icons.check_circle
                                            : Icons.error_outline,
                                        color: match
                                            ? Colors.green
                                            : Colors.red,
                                      ),
                              ),
                            );
                          }),
                          const SizedBox(height: 12),

                          // KONFIRMASI PIN
                          Obx(() {
                            final match = controller.pinMatch.value;
                            return TextFormField(
                              controller: controller.confirmPinC,
                              keyboardType: TextInputType.number,
                              inputFormatters: [
                                FilteringTextInputFormatter.digitsOnly,
                                LengthLimitingTextInputFormatter(6),
                              ],
                              obscureText: true,
                              obscuringCharacter: '*',
                              style: const TextStyle(fontSize: 12),
                              onChanged: controller.onConfirmChanged,
                              decoration: InputDecoration(
                                labelText: 'Konfirmasi PIN *',
                                labelStyle: const TextStyle(fontSize: 12),
                                filled: true,
                                fillColor: Colors.white,
                                border: const OutlineInputBorder(),
                                contentPadding: const EdgeInsets.symmetric(
                                  vertical: 14,
                                  horizontal: 12,
                                ),
                                errorText: controller.confirmErr.value,
                                suffixIcon:
                                    (controller.confirmPinC.text.isEmpty)
                                    ? null
                                    : Icon(
                                        match
                                            ? Icons.check_circle
                                            : Icons.error_outline,
                                        color: match
                                            ? Colors.green
                                            : Colors.red,
                                      ),
                              ),
                            );
                          }),
                          const SizedBox(height: 15),

                          // Nama depan/belakang
                          _textFieldC("Nama Depan *", controller.firstNameC),
                          _textFieldC("Nama Belakang", controller.lastNameC),
                          // Profesi
                          _dropdownSimple(
                            label: "Pilih Profesi *",
                            value: controller.profesi.value.isEmpty
                                ? null
                                : controller.profesi.value,
                            options: const ["Pekerja Bangunan", "User", "Toko"],
                            onChanged: (v) =>
                                controller.profesi.value = v ?? '',
                          ),
                          // Jenis Kelamin
                          _dropdownSimple(
                            label: "Pilih Jenis Kelamin *",
                            value: controller.jenisKelamin.value.isEmpty
                                ? null
                                : controller.jenisKelamin.value,
                            options: const ["Laki-laki", "Perempuan"],
                            onChanged: (v) =>
                                controller.jenisKelamin.value = v ?? '',
                          ),
                          _textFieldC(
                            "Tempat Lahir *",
                            controller.tempatLahirC,
                          ),

                          // Tanggal lahir (date picker)
                          GestureDetector(
                            onTap: () async {
                              final now = DateTime.now();
                              final d = await showDatePicker(
                                context: context,
                                initialDate: DateTime(
                                  now.year - 20,
                                  now.month,
                                  now.day,
                                ),
                                firstDate: DateTime(1900),
                                lastDate: now,
                              );
                              if (d != null) {
                                controller.tanggalLahir = d;
                                controller.tanggalLahirC.text =
                                    "${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}";
                              }
                            },
                            child: AbsorbPointer(
                              child: _textFieldC(
                                "Tanggal Lahir *",
                                controller.tanggalLahirC,
                              ),
                            ),
                          ),

                          _textFieldC(
                            "Email",
                            controller.emailC,
                            keyboardType: TextInputType.emailAddress,
                          ),
                          _textFieldC("Alamat *", controller.alamatC),

                          const SizedBox(height: 8),

                          // Provinsi
                          Obx(
                            () => controller.isLoadingProvinsi.value
                                ? const Center(
                                    child: CircularProgressIndicator(),
                                  )
                                : DropdownButtonFormField<RegionItem>(
                                    value: controller.selectedProvinsi.value,
                                    decoration: _ddDecoration("Provinsi *"),
                                    items: controller.provinsiList
                                        .map(
                                          (item) => DropdownMenuItem(
                                            value: item,
                                            child: Text(item.name),
                                          ),
                                        )
                                        .toList(),
                                    onChanged: (val) {
                                      controller.selectedProvinsi.value = val;
                                      controller.selectedKota.value = null;
                                      controller.selectedKecamatan.value = null;
                                      controller.selectedKelurahan.value = null;
                                      controller.selectedKodePos.value = '';
                                      if (val != null)
                                        controller.fetchKota(val.code);
                                    },
                                  ),
                          ),
                          const SizedBox(height: 12),

                          // Kota
                          Obx(
                            () => controller.isLoadingKota.value
                                ? const Center(
                                    child: CircularProgressIndicator(),
                                  )
                                : DropdownButtonFormField<RegionItem>(
                                    value: controller.selectedKota.value,
                                    decoration: _ddDecoration(
                                      "Kota / Kabupaten *",
                                    ),
                                    items: controller.kotaList
                                        .map(
                                          (item) => DropdownMenuItem(
                                            value: item,
                                            child: Text(item.name),
                                          ),
                                        )
                                        .toList(),
                                    onChanged: (val) {
                                      controller.selectedKota.value = val;
                                      controller.selectedKecamatan.value = null;
                                      controller.selectedKelurahan.value = null;
                                      controller.selectedKodePos.value = '';
                                      if (val != null)
                                        controller.fetchKecamatan(val.code);
                                    },
                                  ),
                          ),
                          const SizedBox(height: 12),

                          // Kecamatan
                          Obx(
                            () => controller.isLoadingKecamatan.value
                                ? const Center(
                                    child: CircularProgressIndicator(),
                                  )
                                : DropdownButtonFormField<RegionItem>(
                                    value: controller.selectedKecamatan.value,
                                    decoration: _ddDecoration("Kecamatan *"),
                                    items: controller.kecamatanList
                                        .map(
                                          (item) => DropdownMenuItem(
                                            value: item,
                                            child: Text(item.name),
                                          ),
                                        )
                                        .toList(),
                                    onChanged: (val) {
                                      controller.selectedKecamatan.value = val;
                                      controller.selectedKelurahan.value = null;
                                      controller.selectedKodePos.value = '';
                                      if (val != null)
                                        controller.fetchKelurahan(val.code);
                                    },
                                  ),
                          ),
                          const SizedBox(height: 12),

                          // Kelurahan
                          Obx(
                            () => controller.isLoadingKelurahan.value
                                ? const Center(
                                    child: CircularProgressIndicator(),
                                  )
                                : DropdownButtonFormField<RegionItem>(
                                    value: controller.selectedKelurahan.value,
                                    decoration: _ddDecoration("Kelurahan *"),
                                    items: controller.kelurahanList
                                        .map(
                                          (item) => DropdownMenuItem(
                                            value: item,
                                            child: Text(item.name),
                                          ),
                                        )
                                        .toList(),
                                    onChanged: (val) {
                                      controller.selectedKelurahan.value = val;
                                      controller.selectedKodePos.value = '';
                                      if (val != null)
                                        controller.fetchKodeposByKelurahan(
                                          val.name.toLowerCase(),
                                        );
                                    },
                                  ),
                          ),
                          const SizedBox(height: 12),

                          // Kode Pos
                          Obx(
                            () => controller.isLoadingKodepos.value
                                ? const Center(
                                    child: CircularProgressIndicator(),
                                  )
                                : DropdownButtonFormField<String>(
                                    value:
                                        controller.selectedKodePos.value.isEmpty
                                        ? null
                                        : controller.selectedKodePos.value,
                                    items: controller.kodeposList
                                        .map(
                                          (kode) => DropdownMenuItem(
                                            value: kode,
                                            child: Text(kode),
                                          ),
                                        )
                                        .toList(),
                                    onChanged: (val) =>
                                        controller.selectedKodePos.value =
                                            val ?? '',
                                    decoration: _ddDecoration("Kode Pos *"),
                                  ),
                          ),

                          const SizedBox(height: 24),

                          Obx(
                            () => ElevatedButton(
                              onPressed: controller.loading.value
                                  ? null
                                  : () {
                                      if (_formKey.currentState?.validate() !=
                                          true)
                                        return;
                                      controller.register();
                                    },
                              child: controller.loading.value
                                  ? const SizedBox(
                                      width: 18,
                                      height: 18,
                                      child: CircularProgressIndicator(
                                        strokeWidth: 2,
                                        color: Colors.white,
                                      ),
                                    )
                                  : const Text("DAFTAR"),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ],
    );
  }

  // --- small helpers for this screen ---
  InputDecoration _ddDecoration(String label) => InputDecoration(
    labelText: label,
    labelStyle: const TextStyle(fontSize: 12),
    filled: true,
    fillColor: Colors.white,
    border: const OutlineInputBorder(),
    contentPadding: const EdgeInsets.symmetric(vertical: 14, horizontal: 12),
  );

  Widget _textFieldC(
    String label,
    TextEditingController c, {
    TextInputType? keyboardType,
    int? maxLen,
    bool digitsOnly = false,
    bool obscure = false, // <—
    FormFieldValidator<String>? validator, // <—
  }) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 16),
      child: SizedBox(
        height: 40,
        child: TextFormField(
          controller: c,
          keyboardType: keyboardType,
          inputFormatters: [
            if (maxLen != null) LengthLimitingTextInputFormatter(maxLen),
            if (digitsOnly) FilteringTextInputFormatter.digitsOnly,
          ],
          style: const TextStyle(fontSize: 12),
          obscureText: obscure, // <—
          obscuringCharacter: '*', // <— jadi "******"
          validator: validator, // <—
          decoration: InputDecoration(
            labelText: label,
            labelStyle: const TextStyle(fontSize: 12),
            filled: true,
            fillColor: Colors.white,
            border: const OutlineInputBorder(),
            contentPadding: const EdgeInsets.symmetric(
              vertical: 14,
              horizontal: 12,
            ),
          ),
        ),
      ),
    );
  }

  Widget _dropdownSimple({
    required String label,
    required List<String> options,
    String? value,
    required ValueChanged<String?> onChanged,
  }) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 16),
      child: SizedBox(
        height: 40,
        child: DropdownButtonFormField<String>(
          value: value,
          decoration: _ddDecoration(label),
          items: options
              .map((e) => DropdownMenuItem(value: e, child: Text(e)))
              .toList(),
          onChanged: onChanged,
        ),
      ),
    );
  }
}
