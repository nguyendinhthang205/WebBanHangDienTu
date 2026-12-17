// NovaTech Store — Retail UI Script (Carousel, Mega-Menu, Search, Countdown, Compare, Wishlist, PDP Variants)
(function () {
  // 1. Mega-menu toggle
  const megaBtn = document.getElementById('megaMenuBtn');
  const megaPanel = document.getElementById('megaMenuPanel');
  if (megaBtn && megaPanel) {
    megaBtn.addEventListener('click', function (ev) {
      ev.stopPropagation();
      megaPanel.classList.toggle('open');
    });
    document.addEventListener('click', function (ev) {
      if (!ev.target.closest('#megaMenuPanel') && !ev.target.closest('#megaMenuBtn')) {
        megaPanel.classList.remove('open');
      }
    });
  }

  // 2. Province / Area preference
  const provSelect = document.getElementById('provinceSelect');
  if (provSelect) {
    try {
      const savedProv = localStorage.getItem('novatech_province');
      if (savedProv) provSelect.value = savedProv;
      provSelect.addEventListener('change', function () {
        localStorage.setItem('novatech_province', provSelect.value);
        syncBranchFilter(provSelect.value);
      });
    } catch { }
  }
  function syncBranchFilter(prov) {
    const branchSel = document.getElementById('pdpBranchProvince');
    if (branchSel && prov) {
      branchSel.value = prov;
      branchSel.dispatchEvent(new Event('change'));
    }
  }

  // 3. Hero Banner Carousel
  const carousel = document.getElementById('heroCarousel');
  if (carousel) {
    const slides = Array.from(carousel.querySelectorAll('.hero-slide'));
    const dots = Array.from(carousel.querySelectorAll('.carousel-dot'));
    const prevBtn = carousel.querySelector('.carousel-prev');
    const nextBtn = carousel.querySelector('.carousel-next');
    let current = 0;
    let autoTimer = null;

    function showSlide(idx) {
      if (slides.length === 0) return;
      current = (idx + slides.length) % slides.length;
      slides.forEach((s, i) => s.classList.toggle('active', i === current));
      dots.forEach((d, i) => d.classList.toggle('active', i === current));
    }
    function startAuto() {
      stopAuto();
      if (slides.length > 1) autoTimer = setInterval(() => showSlide(current + 1), 5000);
    }
    function stopAuto() { if (autoTimer) clearInterval(autoTimer); autoTimer = null; }

    if (prevBtn) prevBtn.addEventListener('click', () => { showSlide(current - 1); startAuto(); });
    if (nextBtn) nextBtn.addEventListener('click', () => { showSlide(current + 1); startAuto(); });
    dots.forEach((d, i) => d.addEventListener('click', () => { showSlide(i); startAuto(); }));
    carousel.addEventListener('mouseenter', stopAuto);
    carousel.addEventListener('mouseleave', startAuto);
    startAuto();
  }

  // 4. Flash Sale Live Countdown & Tabs
  const cdH = document.getElementById('fsHours');
  const cdM = document.getElementById('fsMins');
  const cdS = document.getElementById('fsSecs');
  if (cdH && cdM && cdS) {
    function tickCountdown() {
      const now = new Date();
      const end = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59, 59);
      let diff = Math.max(0, Math.floor((end - now) / 1000));
      const h = Math.floor(diff / 3600);
      diff %= 3600;
      const m = Math.floor(diff / 60);
      const s = diff % 60;
      cdH.textContent = String(h).padStart(2, '0');
      cdM.textContent = String(m).padStart(2, '0');
      cdS.textContent = String(s).padStart(2, '0');
    }
    tickCountdown();
    setInterval(tickCountdown, 1000);
  }
  document.querySelectorAll('[data-flash-tab]').forEach(tab => {
    tab.addEventListener('click', function () {
      const group = this.getAttribute('data-flash-tab');
      document.querySelectorAll('[data-flash-tab]').forEach(b => b.classList.toggle('active', b === this));
      const cards = Array.from(document.querySelectorAll('[data-flash-item]'));
      let shown = 0;
      cards.forEach(c => {
        const g = c.getAttribute('data-flash-item');
        const match = (group === 'all' || g === group) && shown < 4;
        c.style.display = match ? '' : 'none';
        if (match) shown++;
      });
    });
  });

  // 5. Header Instant Search Dropdown
  const hsInput = document.getElementById('headerSearchInput');
  const hsDropdown = document.getElementById('headerSearchDropdown');
  if (hsInput && hsDropdown) {
    let hsTimer = null;
    let hsSeq = 0;
    let hsCtrl = null;

    async function fetchHeaderSuggest(q) {
      const trimmed = q.trim();
      if (!trimmed) {
        hsDropdown.classList.remove('open');
        hsDropdown.innerHTML = '';
        return;
      }
      const seq = ++hsSeq;
      if (hsCtrl && typeof hsCtrl.abort === 'function') hsCtrl.abort();
      hsCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;

      try {
        const res = await fetch('/TimKiem/Api?q=' + encodeURIComponent(trimmed), {
          signal: hsCtrl ? hsCtrl.signal : undefined
        });
        if (!res.ok || seq !== hsSeq) return;
        const data = await res.json();
        if (seq !== hsSeq) return;

        const items = (data.items || []).slice(0, 6);
        if (items.length === 0) {
          hsDropdown.innerHTML = '<div style="padding:12px 14px; font-size:13px; color:#64748b;">Không tìm thấy sản phẩm phù hợp.</div>';
          hsDropdown.classList.add('open');
          return;
        }
        const rows = items.map(item => {
          const url = safeUrl(item.url);
          const thumb = item.imageUrl
            ? `<img src="${escapeHtml(safeUrl(item.imageUrl))}" alt="" class="hs-thumb" />`
            : `<div class="hs-thumb" style="display:flex;align-items:center;justify-content:center;font-weight:800;color:#2563eb;background:#eff6ff;">#</div>`;
          return `
            <a href="${escapeHtml(url)}" class="hs-item">
              ${thumb}
              <div class="hs-info">
                <div class="hs-title">${item.highlightedTitle}</div>
                <div class="hs-sub">${escapeHtml(item.subtitle)}</div>
              </div>
              <div class="hs-price">${escapeHtml((item.priceText || '').split('(')[0].trim())}</div>
            </a>`;
        }).join('');
        hsDropdown.innerHTML = rows + `<a href="/TimKiem" class="hs-footer">Xem tất cả ${Number(data.totalCount || items.length)} kết quả →</a>`;
        hsDropdown.classList.add('open');
      } catch (err) {
        if (err && err.name === 'AbortError') return;
      }
    }

    hsInput.addEventListener('input', function () {
      clearTimeout(hsTimer);
      hsTimer = setTimeout(() => fetchHeaderSuggest(hsInput.value), 140);
    });
    hsInput.addEventListener('focus', function () {
      if (hsInput.value.trim() && hsDropdown.innerHTML.trim()) hsDropdown.classList.add('open');
    });
    document.addEventListener('click', function (ev) {
      if (!ev.target.closest('.header-search')) hsDropdown.classList.remove('open');
    });
  }

  // 6. Compare & Wishlist Management (localStorage persisted)
  const COMPARE_KEY = 'novatech_compare_items';
  const WISH_KEY = 'novatech_wishlist_items';

  function loadStoreList(key) {
    try { return JSON.parse(localStorage.getItem(key) || '[]'); } catch { return []; }
  }
  function saveStoreList(key, arr) {
    try { localStorage.setItem(key, JSON.stringify(arr)); } catch { }
  }

  function renderCompareUI() {
    const list = loadStoreList(COMPARE_KEY);
    const navCount = document.getElementById('compareNavCount');
    if (navCount) navCount.textContent = String(list.length);

    document.querySelectorAll('[data-compare-code]').forEach(btn => {
      const code = btn.getAttribute('data-compare-code');
      const active = list.some(x => x.code === code);
      btn.classList.toggle('active', active);
      if (btn.getAttribute('data-compact') === 'true') {
        btn.textContent = active ? '✓' : '⇄';
        btn.title = active ? 'Bỏ chọn so sánh' : 'So sánh sản phẩm';
      } else {
        btn.textContent = active ? '✓ Đã chọn so sánh' : '+ So sánh';
      }
    });

    const tray = document.getElementById('compareTray');
    const trayItems = document.getElementById('compareTrayItems');
    const trayGo = document.getElementById('compareTrayGo');
    if (tray && trayItems && trayGo) {
      tray.classList.toggle('visible', list.length > 0 && !location.pathname.toLowerCase().startsWith('/home/chitiet'));
      trayItems.innerHTML = list.map(it =>
        `<span class="badge badge-blue" style="padding:5px 10px; font-size:12px;">${escapeHtml(it.name)} <button type="button" data-remove-compare="${escapeHtml(it.code)}" style="background:none;border:none;cursor:pointer;font-weight:800;color:#1e40af;">×</button></span>`
      ).join(' ');
      trayGo.href = '/SoSanh?ids=' + encodeURIComponent(list.map(x => x.code).join(','));
      trayGo.textContent = `So sánh ngay (${list.length} SP) →`;
    }
  }

  function renderWishlistUI() {
    const list = loadStoreList(WISH_KEY);
    const badge = document.getElementById('wishlistCount');
    if (badge) badge.textContent = String(list.length);

    document.querySelectorAll('[data-wish-code]').forEach(btn => {
      const code = btn.getAttribute('data-wish-code');
      const active = list.some(x => x.code === code);
      btn.classList.toggle('wish-active', active);
      btn.textContent = active ? '♥' : '♡';
    });

    const dd = document.getElementById('wishlistDropdown');
    if (dd) {
      if (list.length === 0) {
        dd.innerHTML = '<div style="padding:14px; font-size:13px; color:#64748b;">Chưa có sản phẩm yêu thích nào. Nhấn ♡ trên thẻ sản phẩm để lưu nhanh.</div>';
      } else {
        dd.innerHTML = list.map(it => `
          <a href="/Home/ChiTiet/${escapeHtml(it.code)}" class="hs-item">
            <img src="${escapeHtml(safeUrl(it.img))}" alt="" class="hs-thumb" />
            <div class="hs-info">
              <div class="hs-title">${escapeHtml(it.name)}</div>
              <div class="hs-price">${escapeHtml(it.price)}</div>
            </div>
          </a>`).join('') + '<button type="button" id="clearWishlistBtn" class="hs-footer" style="width:100%; border:none; cursor:pointer;">Xóa danh sách yêu thích</button>';
      }
    }
  }

  document.addEventListener('click', function (ev) {
    const cmpBtn = ev.target.closest('[data-compare-code]');
    if (cmpBtn) {
      const code = cmpBtn.getAttribute('data-compare-code');
      const name = cmpBtn.getAttribute('data-compare-name') || code;
      let list = loadStoreList(COMPARE_KEY);
      if (list.some(x => x.code === code)) {
        list = list.filter(x => x.code !== code);
      } else {
        if (list.length >= 4) list.shift();
        list.push({ code, name });
      }
      saveStoreList(COMPARE_KEY, list);
      renderCompareUI();
      return;
    }
    const remBtn = ev.target.closest('[data-remove-compare]');
    if (remBtn) {
      const code = remBtn.getAttribute('data-remove-compare');
      saveStoreList(COMPARE_KEY, loadStoreList(COMPARE_KEY).filter(x => x.code !== code));
      renderCompareUI();
      return;
    }
    if (ev.target.id === 'compareTrayClear') {
      saveStoreList(COMPARE_KEY, []);
      renderCompareUI();
      return;
    }
    const wishBtn = ev.target.closest('[data-wish-code]');
    if (wishBtn) {
      const code = wishBtn.getAttribute('data-wish-code');
      const name = wishBtn.getAttribute('data-wish-name') || code;
      const price = wishBtn.getAttribute('data-wish-price') || '';
      const img = wishBtn.getAttribute('data-wish-img') || '/images/products/sp01.png';
      let list = loadStoreList(WISH_KEY);
      if (list.some(x => x.code === code)) {
        list = list.filter(x => x.code !== code);
      } else {
        list.unshift({ code, name, price, img });
      }
      saveStoreList(WISH_KEY, list);
      renderWishlistUI();
      return;
    }
    if (ev.target.id === 'wishlistToggleBtn' || ev.target.closest('#wishlistToggleBtn')) {
      ev.stopPropagation();
      const dd = document.getElementById('wishlistDropdown');
      if (dd) dd.classList.toggle('open');
      return;
    }
    if (ev.target.id === 'clearWishlistBtn') {
      saveStoreList(WISH_KEY, []);
      renderWishlistUI();
      return;
    }
    if (!ev.target.closest('.wishlist-wrap')) {
      const dd = document.getElementById('wishlistDropdown');
      if (dd) dd.classList.remove('open');
    }
  });
  renderCompareUI();
  renderWishlistUI();

  // 7. Product Detail Page Interactivity (Gallery, Variants, Colors, Trade-In, Branches, Modals, Sticky Bar)
  const pdpBaseEl = document.getElementById('pdpPricingRoot');
  if (pdpBaseEl) {
    const basePrice = Number(pdpBaseEl.getAttribute('data-base-price') || 0);
    const baseOldPrice = Number(pdpBaseEl.getAttribute('data-base-old') || 0);
    let variantDelta = 0;
    let colorDelta = 0;

    function formatVnd(val) {
      return Math.round(val).toLocaleString('vi-VN') + ' đ';
    }
    function refreshPdpPrice() {
      const finalPrice = Math.max(0, basePrice + variantDelta + colorDelta);
      const finalOld = baseOldPrice > basePrice ? baseOldPrice + variantDelta + colorDelta : 0;
      const monthly = Math.round(finalPrice / 12);

      document.querySelectorAll('[data-pdp-price]').forEach(el => { el.textContent = formatVnd(finalPrice); });
      document.querySelectorAll('[data-pdp-old-price]').forEach(el => {
        el.textContent = finalOld > finalPrice ? formatVnd(finalOld) : '';
      });
      document.querySelectorAll('[data-pdp-installment]').forEach(el => {
        el.textContent = formatVnd(monthly) + '/tháng (0%)';
      });
      [6, 9, 12].forEach(m => {
        const el = document.getElementById('instMonth' + m);
        if (el) el.textContent = formatVnd(Math.round(finalPrice / m)) + '/tháng';
      });
      refreshTradeIn(finalPrice);
    }

    function refreshTradeIn(currentPrice) {
      const tiSel = document.getElementById('tradeInDeviceSelect');
      const tiOut = document.getElementById('tradeInNetPrice');
      if (tiSel && tiOut) {
        const val = Number(tiSel.value || 0);
        const net = Math.max(0, currentPrice - val);
        tiOut.textContent = formatVnd(net);
      }
    }

    document.querySelectorAll('[data-variant-delta]').forEach(btn => {
      btn.addEventListener('click', function () {
        document.querySelectorAll('[data-variant-delta]').forEach(b => b.classList.remove('active'));
        this.classList.add('active');
        variantDelta = Number(this.getAttribute('data-variant-delta') || 0);
        refreshPdpPrice();
      });
    });

    document.querySelectorAll('[data-color-delta]').forEach(btn => {
      btn.addEventListener('click', function () {
        document.querySelectorAll('[data-color-delta]').forEach(b => b.classList.remove('active'));
        this.classList.add('active');
        colorDelta = Number(this.getAttribute('data-color-delta') || 0);
        const img = this.getAttribute('data-color-img');
        const mainImg = document.getElementById('pdpMainImg');
        if (img && mainImg) mainImg.src = img;
        refreshPdpPrice();
      });
    });

    document.querySelectorAll('[data-gallery-src]').forEach(btn => {
      btn.addEventListener('click', function () {
        document.querySelectorAll('[data-gallery-src]').forEach(b => b.classList.remove('active'));
        this.classList.add('active');
        const mainImg = document.getElementById('pdpMainImg');
        const capEl = document.getElementById('pdpGalleryCaption');
        if (mainImg) mainImg.src = this.getAttribute('data-gallery-src') || '';
        if (capEl) capEl.textContent = this.getAttribute('data-gallery-caption') || '';
      });
    });

    const tiSel = document.getElementById('tradeInDeviceSelect');
    if (tiSel) {
      tiSel.addEventListener('change', () => refreshTradeIn(Math.max(0, basePrice + variantDelta + colorDelta)));
    }

    const branchSel = document.getElementById('pdpBranchProvince');
    if (branchSel) {
      branchSel.addEventListener('change', function () {
        const val = this.value;
        document.querySelectorAll('[data-branch-prov]').forEach(row => {
          row.style.display = (!val || val === 'Tất cả' || row.getAttribute('data-branch-prov') === val) ? '' : 'none';
        });
      });
    }

    const stickyBar = document.getElementById('pdpStickyBar');
    if (stickyBar) {
      window.addEventListener('scroll', function () {
        stickyBar.classList.toggle('visible', window.scrollY > 560);
      }, { passive: true });
    }
    refreshPdpPrice();
  }

  // Modals (Spec modal / Installment modal)
  document.querySelectorAll('[data-open-modal]').forEach(btn => {
    btn.addEventListener('click', function () {
      const m = document.getElementById(this.getAttribute('data-open-modal'));
      if (m) m.classList.add('open');
    });
  });
  document.querySelectorAll('[data-close-modal], .nt-modal').forEach(el => {
    el.addEventListener('click', function (ev) {
      if (ev.target === el || ev.target.hasAttribute('data-close-modal')) {
        const modal = el.classList.contains('nt-modal') ? el : el.closest('.nt-modal');
        if (modal) modal.classList.remove('open');
      }
    });
  });

  // 8. AJAX Live Search trên trang /TimKiem
  const liveInput = document.getElementById('liveSearchInput');
  if (liveInput) {
    let timer = null;
    let searchSeq = 0;
    let activeController = null;
    const statsEl = document.getElementById('liveSearchStats');
    const resultsEl = document.getElementById('liveSearchResults');

    async function runSearch(q) {
      const seq = ++searchSeq;
      if (activeController && typeof activeController.abort === 'function') activeController.abort();
      activeController = typeof AbortController !== 'undefined' ? new AbortController() : null;

      try {
        const res = await fetch('/TimKiem/Api?q=' + encodeURIComponent(q), {
          signal: activeController ? activeController.signal : undefined
        });
        if (!res.ok || seq !== searchSeq) return;
        const data = await res.json();
        if (seq !== searchSeq) return;

        if (statsEl) {
          statsEl.innerHTML =
            `Tìm thấy <strong>${Number(data.totalCount || 0)}</strong> kết quả trong <strong>${Number(data.elapsedMs || 0)} ms</strong>` +
            (data.normalizedQuery ? ` • Từ khóa: <strong>${escapeHtml(data.normalizedQuery)}</strong>` : '');
        }
        if (!resultsEl) return;
        if (!data.items || data.items.length === 0) {
          resultsEl.innerHTML = '<div class="alert alert-warn">Không tìm thấy kết quả phù hợp với từ khóa vừa nhập.</div>';
          return;
        }
        resultsEl.innerHTML = data.items.map(item => {
          const url = safeUrl(item.url);
          const thumbHtml = item.imageUrl
            ? `<img src="${escapeHtml(safeUrl(item.imageUrl))}" alt="" style="width:52px;height:52px;object-fit:contain;border:1px solid #e2e8f0;border-radius:8px;padding:3px;background:#fff;flex-shrink:0;" />`
            : '';
          return `
          <div class="card" style="margin-bottom:10px; padding:13px 16px; display:flex; justify-content:space-between; align-items:center; gap:12px; flex-wrap:wrap;">
            <div style="display:flex; align-items:center; gap:12px; flex:1; min-width:220px;">
              ${thumbHtml}
              <div style="min-width:0;">
                <span class="badge ${item.type === 'Sản phẩm' ? 'badge-blue' : item.type === 'Danh mục' ? 'badge-green' : 'badge-yellow'}">${escapeHtml(item.type)}</span>
                <span class="mono" style="margin-left:6px;">${escapeHtml(item.code)}</span>
                <div style="font-size:15.5px; font-weight:700; margin-top:4px;">
                  <a href="${escapeHtml(url)}">${item.highlightedTitle}</a>
                </div>
                <div style="font-size:12.5px; color:#64748b; margin-top:2px;">${escapeHtml(item.subtitle)}</div>
              </div>
            </div>
            <div style="text-align:right;">
              <div style="font-weight:800; color:#dc2626; font-size:14.5px;">${escapeHtml(item.priceText)}</div>
              <a href="${escapeHtml(url)}" class="btn btn-outline btn-sm" style="margin-top:6px;">Xem chi tiết →</a>
            </div>
          </div>`;
        }).join('');
      } catch (err) {
        if (err && err.name === 'AbortError') return;
      }
    }

    liveInput.addEventListener('input', function () {
      clearTimeout(timer);
      timer = setTimeout(() => runSearch(liveInput.value), 140);
    });
    document.querySelectorAll('[data-quick-search]').forEach(btn => {
      btn.addEventListener('click', function () {
        liveInput.value = this.getAttribute('data-quick-search') || '';
        runSearch(liveInput.value);
        liveInput.focus();
      });
    });
  }

  // 9. Admin Order Lines & Data Form Fill Helpers + Demo Login
  const addLineBtn = document.getElementById('btnAddOrderLine');
  const orderContainer = document.getElementById('orderLinesContainer');
  if (addLineBtn && orderContainer) {
    addLineBtn.addEventListener('click', function () {
      const template = document.getElementById('orderLineTemplate');
      if (template) orderContainer.insertAdjacentHTML('beforeend', template.innerHTML);
    });
    orderContainer.addEventListener('click', function (ev) {
      const removeBtn = ev.target.closest('[data-remove-order-line]');
      if (!removeBtn) return;
      const rows = orderContainer.querySelectorAll('.order-line-row');
      if (rows.length > 1) removeBtn.closest('.order-line-row')?.remove();
    });
  }

  document.querySelectorAll('[data-fill-form]').forEach(btn => {
    btn.addEventListener('click', function () {
      const form = document.getElementById(this.getAttribute('data-fill-form'));
      if (!form) return;
      const modeSelect = form.querySelector('select[name="isUpdate"]');
      if (modeSelect) modeSelect.value = 'true';
      Array.from(this.attributes).forEach(attr => {
        if (!attr.name.startsWith('data-f-')) return;
        const fieldLower = attr.name.slice('data-f-'.length);
        form.querySelectorAll('input, select, textarea').forEach(el => {
          if ((el.name || '').toLowerCase() !== fieldLower || el.type === 'hidden') return;
          if (el.type === 'checkbox') el.checked = attr.value.toLowerCase() === 'true';
          else el.value = attr.value;
        });
      });
      const passInput = form.querySelector('input[name="MatKhau"]');
      if (passInput) passInput.value = '';
      form.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    });
  });

  document.querySelectorAll('[data-demo-user]').forEach(btn => {
    btn.addEventListener('click', function () {
      const u = document.getElementById('loginUsername');
      const p = document.getElementById('loginPassword');
      if (u) u.value = this.getAttribute('data-demo-user') || '';
      if (p) p.value = this.getAttribute('data-demo-pass') || '';
    });
  });

  // Compare page add selector
  const addCmpSel = document.getElementById('addCompareSelect');
  if (addCmpSel) {
    addCmpSel.addEventListener('change', function () {
      if (!this.value) return;
      const cur = (this.getAttribute('data-current-ids') || '').split(',').filter(Boolean);
      if (!cur.includes(this.value)) {
        if (cur.length >= 4) cur.shift();
        cur.push(this.value);
      }
      location.href = '/SoSanh?ids=' + encodeURIComponent(cur.join(','));
    });
  }

  // 10. Admin Sidebar Mobile Drawer Toggle
  const adminToggle = document.getElementById('adminMenuToggle');
  const adminSidebar = document.getElementById('adminSidebar');
  if (adminToggle && adminSidebar) {
    adminToggle.addEventListener('click', function (ev) {
      ev.stopPropagation();
      adminSidebar.classList.toggle('open');
    });
    document.addEventListener('click', function (ev) {
      if (adminSidebar.classList.contains('open') && !ev.target.closest('#adminSidebar') && !ev.target.closest('#adminMenuToggle')) {
        adminSidebar.classList.remove('open');
      }
    });
  }

  function safeUrl(url) {
    const u = String(url || '').trim();
    if ((u.startsWith('/') && !u.startsWith('//')) || /^https?:\/\//i.test(u)) return u;
    return '/';
  }

  function escapeHtml(str) {
    return String(str || '')
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }
})();
