/**
 * Power Fitness - Live Search, Filter, Sort & AJAX Pagination
 * Automatically enables real-time debounced search, instant dropdown filtration, 
 * live sorting, and AJAX pagination across all data views without full page reloads.
 */
(function () {
    let currentAbortController = null;
    let debounceTimer = null;

    function initLiveFilter() {
        const forms = document.querySelectorAll('.live-filter-form');
        if (!forms.length) return;

        forms.forEach(form => {
            const targetSelector = form.getAttribute('data-target') || '#liveDataContainer';
            const targetEl = document.querySelector(targetSelector);
            if (!targetEl) return;

            // 1. Live text search on every keystroke with 200ms debounce
            const searchInputs = form.querySelectorAll('input[type="text"], input[type="search"]');
            searchInputs.forEach(input => {
                input.setAttribute('autocomplete', 'off');
                input.addEventListener('input', function () {
                    clearTimeout(debounceTimer);
                    debounceTimer = setTimeout(() => {
                        performFetch(form, targetSelector, true);
                    }, 200);
                });
            });

            // 2. Instant live filter on any dropdown change
            const selects = form.querySelectorAll('select');
            selects.forEach(select => {
                select.addEventListener('change', function () {
                    performFetch(form, targetSelector, true);
                });
            });

            // 3. Form submit (e.g. Enter key or clicking Filter button)
            form.addEventListener('submit', function (e) {
                e.preventDefault();
                clearTimeout(debounceTimer);
                performFetch(form, targetSelector, true);
            });

            // 4. Reset button click
            const resetBtn = form.querySelector('a[title*="Reset"], .btn-reset-filters, a[href*="Index"]');
            if (resetBtn) {
                // If it's a reset button inside the form action area
                const isResetAction = resetBtn.classList.contains('btn-outline-secondary') || resetBtn.getAttribute('title')?.includes('Reset');
                if (isResetAction) {
                    resetBtn.addEventListener('click', function (e) {
                        e.preventDefault();
                        clearTimeout(debounceTimer);

                        // Clear text inputs
                        searchInputs.forEach(i => i.value = '');

                        // Reset selects to first option
                        selects.forEach(s => {
                            s.selectedIndex = 0;
                        });

                        // Fetch reset state
                        performFetch(form, targetSelector, true);
                    });
                }
            }
        });

        // 5. Intercept pagination clicks inside liveDataContainer
        document.addEventListener('click', function (e) {
            const link = e.target.closest('a');
            if (!link) return;

            const container = link.closest('#liveDataContainer');
            if (!container) return;

            // Check if link is a pagination control
            const isPaginationLink = link.classList.contains('capsule-arrow') || 
                                     link.classList.contains('capsule-num') || 
                                     link.classList.contains('daily-nav-btn') || 
                                     link.classList.contains('daily-page-num') || 
                                     link.classList.contains('page-link') ||
                                     link.closest('.daily-ui-pagination-container');

            if (isPaginationLink) {
                const href = link.getAttribute('href');
                if (href && href !== '#' && !href.startsWith('javascript:')) {
                    e.preventDefault();
                    fetchUrl(href, '#liveDataContainer', true);
                }
            }
        });

        // 6. Intercept Go to page form submit inside pagination
        document.addEventListener('submit', function (e) {
            const form = e.target;
            const container = form.closest('#liveDataContainer');
            if (!container) return;

            // Only intercept GET forms inside pagination capsule
            if (form.method.toLowerCase() === 'get' && form.closest('.goto-capsule, .daily-ui-pagination-container')) {
                e.preventDefault();
                const formData = new FormData(form);
                const params = new URLSearchParams(formData);
                const action = form.getAttribute('action') || window.location.pathname;
                const url = action + (action.includes('?') ? '&' : '?') + params.toString();
                fetchUrl(url, '#liveDataContainer', true);
            }
        });

        // 7. Handle browser back / forward buttons (popstate)
        window.addEventListener('popstate', function () {
            fetchUrl(window.location.href, '#liveDataContainer', false, true);
        });
    }

    function performFetch(form, targetSelector, resetPage = false) {
        if (currentAbortController) {
            currentAbortController.abort();
        }
        currentAbortController = new AbortController();

        const formData = new FormData(form);
        const params = new URLSearchParams();

        for (const [key, value] of formData.entries()) {
            const trimmed = value !== null ? value.toString().trim() : '';
            if (trimmed !== '') {
                // When performing new search/filter, reset page counter to 1
                if (resetPage && (key === 'pageNumber' || key === 'upcomingPage' || key === 'ongoingPage')) {
                    continue;
                }
                params.append(key, trimmed);
            }
        }

        if (resetPage) {
            if (form.querySelector('[name="upcomingPage"]')) {
                params.set('upcomingPage', '1');
            }
            if (form.querySelector('[name="ongoingPage"]')) {
                params.set('ongoingPage', '1');
            }
            if (form.querySelector('[name="pageNumber"]')) {
                params.set('pageNumber', '1');
            }
        }

        const action = form.getAttribute('action') || window.location.pathname;
        const separator = action.includes('?') ? '&' : '?';
        const url = action + (params.toString() ? separator + params.toString() : '');

        fetchUrl(url, targetSelector, true);
    }

    function fetchUrl(url, targetSelector, updateHistory = true, syncForm = false) {
        const targetEl = document.querySelector(targetSelector);
        if (!targetEl) return;

        if (currentAbortController) {
            currentAbortController.abort();
        }
        currentAbortController = new AbortController();

        targetEl.classList.add('live-loading');

        fetch(url, {
            method: 'GET',
            headers: {
                'X-Requested-With': 'XMLHttpRequest'
            },
            signal: currentAbortController.signal
        })
        .then(response => {
            if (!response.ok) throw new Error('Network response was not ok');
            return response.text();
        })
        .then(html => {
            const parser = new DOMParser();
            const doc = parser.parseFromString(html, 'text/html');
            const newContent = doc.querySelector(targetSelector);

            if (newContent) {
                targetEl.innerHTML = newContent.innerHTML;
            }

            if (updateHistory) {
                window.history.replaceState({ url: url }, '', url);
            }

            if (syncForm) {
                syncFormInputs(url);
            }
        })
        .catch(err => {
            if (err.name !== 'AbortError') {
                console.error('Live filter error:', err);
            }
        })
        .finally(() => {
            targetEl.classList.remove('live-loading');
        });
    }

    function syncFormInputs(url) {
        try {
            const urlObj = new URL(url, window.location.origin);
            const form = document.querySelector('.live-filter-form');
            if (!form) return;

            form.querySelectorAll('input[type="text"], input[type="search"]').forEach(input => {
                input.value = urlObj.searchParams.get(input.name) || '';
            });

            form.querySelectorAll('select').forEach(select => {
                select.value = urlObj.searchParams.get(select.name) || '';
            });
        } catch (e) {
            console.error('Failed to sync form inputs:', e);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initLiveFilter);
    } else {
        initLiveFilter();
    }
})();
