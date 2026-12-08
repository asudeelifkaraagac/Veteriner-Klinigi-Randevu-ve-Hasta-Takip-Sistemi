(function ($) {
    if (!$ || !$.validator) return;
    var f = $.validator.format;
    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        remote: "Lütfen bu alanı düzeltin.",
        email: "Geçerli bir e-posta adresi girin.",
        url: "Geçerli bir adres girin.",
        date: "Geçerli bir tarih girin.",
        dateISO: "Geçerli bir tarih girin.",
        number: "Geçerli bir sayı girin.",
        digits: "Sadece rakam girin.",
        equalTo: "Aynı değeri tekrar girin.",
        maxlength: f("En fazla {0} karakter girin."),
        minlength: f("En az {0} karakter girin."),
        rangelength: f("{0} ile {1} karakter arasında bir değer girin."),
        range: f("{0} ile {1} arasında bir değer girin."),
        max: f("{0} veya daha küçük bir değer girin."),
        min: f("{0} veya daha büyük bir değer girin.")
    });

    // Virgüllü ondalık (12,5) kabul et
    function sayi(v) { return parseFloat(String(v).replace(/\./g, "").replace(",", ".")); }
    $.validator.methods.number = function (v, el) {
        return this.optional(el) || /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$|^-?\d+(?:\.\d+)?$/.test(v);
    };
    $.validator.methods.min = function (v, el, p) { return this.optional(el) || sayi(v) >= p; };
    $.validator.methods.max = function (v, el, p) { return this.optional(el) || sayi(v) <= p; };
    $.validator.methods.range = function (v, el, p) { return this.optional(el) || (sayi(v) >= p[0] && sayi(v) <= p[1]); };
})(window.jQuery);