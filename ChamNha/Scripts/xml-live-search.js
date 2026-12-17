(function () {
    var search = document.getElementById('xml-search');
    var box = document.getElementById('xml-suggest');
    if (!search || !box) {
        return;
    }

    search.addEventListener('input', function () {
        var query = search.value;
        if (!query) {
            box.innerHTML = '';
            return;
        }

        fetch(search.getAttribute('data-url') + '?term=' + encodeURIComponent(query))
            .then(function (response) { return response.json(); })
            .then(function (items) {
                var html = '';
                for (var i = 0; i < items.length; i++) {
                    html += '<div><b>' + items[i].TenSP + '</b> - ' +
                        Number(items[i].GiaBan).toLocaleString('vi-VN') + ' VNĐ</div>';
                }
                box.innerHTML = html;
            });
    });
}());
