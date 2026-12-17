(function () {
    var input = document.getElementById('store-search');
    var results = document.getElementById('store-search-results');
    if (!input || !results) return;

    var timer = null;
    function fetchResults(value) {
        var url = input.getAttribute('data-url');
        if (!url) return;
        fetch(url + '?q=' + encodeURIComponent(value))
            .then(function (response) { return response.text(); })
            .then(function (html) {
                results.innerHTML = html;
                results.hidden = !html;
            })
            .catch(function () { results.hidden = true; });
    }

    input.addEventListener('input', function () {
        if (timer) window.clearTimeout(timer);
        var value = input.value.trim();
        if (!value) {
            results.innerHTML = '';
            results.hidden = true;
            return;
        }
        timer = window.setTimeout(function () { fetchResults(value); }, 180);
    });

    input.addEventListener('focus', function () {
        if (input.value.trim() && results.innerHTML.trim()) {
            results.hidden = false;
        }
    });

    input.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') results.hidden = true;
    });

    document.addEventListener('click', function (event) {
        var form = input.closest('.header-search');
        if (form && !form.contains(event.target)) results.hidden = true;
    });
}());
