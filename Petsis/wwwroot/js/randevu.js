// Randevu formu: seçilen hizmet ve tarihe göre uygun hekim/saatleri getirir (jQuery + AJAX)
$(function () {
    const $hizmet = $("#HizmetId"), $tarih = $("#Tarih"), $hekim = $("#VeterinerId"), $saat = $("#Saat"), $kutu = $("#uygunSaatler");

    function hekimleriFiltrele() {
        const hizmetId = $hizmet.val();
        $hekim.find("option[data-hizmetler]").each(function () {
            const verir = hizmetId === "0" || $(this).data("hizmetler").toString().split(",").includes(hizmetId);
            $(this).prop("hidden", !verir).prop("disabled", !verir);
        });
        if ($hekim.find("option:selected").prop("disabled")) $hekim.val("0");
    }

    function saatleriGetir() {
        const hizmetId = $hizmet.val(), tarih = $tarih.val();
        if (!hizmetId || hizmetId === "0" || !tarih) { $kutu.text("Hizmet ve tarih seçin."); return; }
        $kutu.text("Yükleniyor...");
        $.getJSON("/Randevu/UygunSaatler", { hizmetId, tarih }).done(function (liste) {
            $kutu.empty();
            if (liste.length === 0) { $kutu.text("Bu tarihte uygun saat yok. Başka bir gün deneyin."); return; }
            liste.forEach(function (h) {
                const $satir = $("<div class='slot-row'></div>").append($("<div class='slot-vet'></div>").text(h.adSoyad));
                const $saatler = $("<div class='slot-list'></div>");
                h.saatler.forEach(function (s) {
                    const secili = $hekim.val() == h.veterinerId && ($saat.val() || "").startsWith(s);
                    $("<button type='button' class='slot'></button>").text(s).toggleClass("active", secili)
                        .on("click", function () {
                            $hekim.val(h.veterinerId); $saat.val(s);
                            $kutu.find(".slot").removeClass("active"); $(this).addClass("active");
                        }).appendTo($saatler);
                });
                $kutu.append($satir.append($saatler));
            });
        }).fail(function () { $kutu.text("Uygun saatler alınamadı."); });
    }

    $hizmet.on("change", function () { hekimleriFiltrele(); saatleriGetir(); });
    $tarih.on("change", saatleriGetir);
    hekimleriFiltrele();
    saatleriGetir();
});
