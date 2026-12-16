(function () {
    "use strict";

    function showLuxuryToast(message, title = "Nazara Cafe", type = "success") {
        const stack = document.getElementById("nzrToastStack");
        if (!stack) return;

        const iconClass = type === "error"
            ? "bi-exclamation-triangle-fill text-danger"
            : "bi-check-circle-fill text-gold";

        const toastEl = document.createElement("div");
        toastEl.className = "toast show nzr-glass border-0 mb-2";
        toastEl.setAttribute("role", "alert");
        toastEl.style.border = type === "error"
            ? "1px solid rgba(220, 53, 69, 0.55)"
            : "1px solid rgba(212, 175, 55, 0.55)";

        toastEl.innerHTML = `
            <div class="toast-header bg-transparent text-light border-bottom border-secondary border-opacity-25">
                <i class="bi ${iconClass} me-2"></i>
                <strong class="me-auto text-gold">${escapeHtml(title)}</strong>
                <small class="text-muted-cream">Now</small>
                <button type="button" class="btn-close btn-close-white ms-2" aria-label="Close"></button>
            </div>
            <div class="toast-body text-light small">
                ${escapeHtml(message)}
            </div>
        `;

        toastEl.querySelector(".btn-close")?.addEventListener("click", () => toastEl.remove());
        stack.appendChild(toastEl);

        setTimeout(() => {
            toastEl.classList.remove("show");
            setTimeout(() => toastEl.remove(), 250);
        }, 4200);
    }

    function escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    function getNotificationIcon(type) {
        switch (type) {
            case "Cart":
                return '<i class="bi bi-bag-plus-fill text-gold fs-5"></i>';
            case "Checkout":
                return '<i class="bi bi-receipt-cutoff text-success fs-5"></i>';
            case "OrderStatus":
                return '<i class="bi bi-cup-hot-fill text-warning fs-5"></i>';
            default:
                return '<i class="bi bi-bell-fill text-gold fs-5"></i>';
        }
    }

    function pulseNavbarBadges() {
        const cartBadge = document.getElementById("navCartBadge");
        const bellBtn = document.getElementById("navBellBtn");
        if (cartBadge) {
            cartBadge.classList.remove("nzr-pulse");
            void cartBadge.offsetWidth;
            cartBadge.classList.add("nzr-pulse");
        }
        if (bellBtn) {
            bellBtn.classList.remove("nzr-pulse");
            void bellBtn.offsetWidth;
            bellBtn.classList.add("nzr-pulse");
        }
    }

    async function refreshNotificationsAndCart(pulse = false) {
        try {
            const resp = await fetch("/Home/GetNotifications", { cache: "no-store" });
            if (!resp.ok) return;
            const data = await resp.json();

            const cartBadge = document.getElementById("navCartBadge");
            if (cartBadge) {
                cartBadge.textContent = data.cartCount ?? 0;
                cartBadge.style.display = (data.cartCount ?? 0) > 0 ? "inline-flex" : "none";
            }

            const unreadBadge = document.getElementById("navNotifBadge");
            if (unreadBadge) {
                const count = data.unreadCount ?? 0;
                unreadBadge.textContent = count;
                unreadBadge.style.display = count > 0 ? "inline-flex" : "none";
            }

            const listContainer = document.getElementById("navNotifList");
            if (listContainer) {
                if (!data.isLoggedIn) {
                    listContainer.innerHTML = `
                        <div class="p-3 text-center small text-muted-cream">
                            Sign in to receive instant cart, checkout, and order status notifications.
                        </div>`;
                } else if (!data.items || data.items.length === 0) {
                    listContainer.innerHTML = `
                        <div class="p-3 text-center small text-muted-cream">
                            No notifications yet. Add a drink or pastry to get started!
                        </div>`;
                } else {
                    listContainer.innerHTML = data.items.map(item => `
                        <a href="${escapeHtml(item.targetUrl)}"
                           data-notif-id="${item.id}"
                           class="nzr-notif-item ${item.isRead ? "" : "unread"}">
                            <div class="d-flex gap-2 align-items-start">
                                <div class="mt-0.5">${getNotificationIcon(item.type)}</div>
                                <div class="flex-grow-1">
                                    <div class="d-flex justify-content-between align-items-center">
                                        <span class="fw-semibold small text-light">${escapeHtml(item.title)}</span>
                                        <span class="small text-muted-cream ms-2">${escapeHtml(item.timeAgo)}</span>
                                    </div>
                                    <div class="small text-muted-cream mt-0.5">${escapeHtml(item.message)}</div>
                                </div>
                            </div>
                        </a>
                    `).join("");

                    listContainer.querySelectorAll("[data-notif-id]").forEach(el => {
                        el.addEventListener("click", function () {
                            const id = this.getAttribute("data-notif-id");
                            if (id) {
                                navigator.sendBeacon?.(`/Home/MarkNotificationRead?id=${encodeURIComponent(id)}`) ||
                                    fetch(`/Home/MarkNotificationRead?id=${encodeURIComponent(id)}`, { method: "POST" });
                            }
                        });
                    });
                }
            }

            if (pulse) {
                pulseNavbarBadges();
            }
        } catch (err) {
            console.error("Failed to refresh notifications:", err);
        }
    }

    function bindAjaxAddToCartForms() {
        document.querySelectorAll("form.js-add-to-cart-form").forEach(form => {
            form.addEventListener("submit", async function (e) {
                e.preventDefault();
                const submitBtn = form.querySelector("button[type='submit']");
                if (submitBtn) submitBtn.disabled = true;

                try {
                    const formData = new FormData(form);
                    const resp = await fetch(form.action, {
                        method: "POST",
                        headers: {
                            "X-Requested-With": "XMLHttpRequest",
                            "Accept": "application/json"
                        },
                        body: formData
                    });

                    const result = await resp.json();
                    if (result.requireLogin && result.loginUrl) {
                        window.location.href = result.loginUrl;
                        return;
                    }

                    if (result.success) {
                        showLuxuryToast(result.message, "Added to Cart", "success");
                        await refreshNotificationsAndCart(true);
                    } else {
                        showLuxuryToast(result.message || "Could not add item to cart.", "Nazara Cafe", "error");
                    }
                } catch {
                    form.submit();
                } finally {
                    if (submitBtn) submitBtn.disabled = false;
                }
            });
        });
    }

    function bindMarkAllRead() {
        const btn = document.getElementById("markAllNotifReadBtn");
        if (!btn) return;

        btn.addEventListener("click", async function (e) {
            e.preventDefault();
            e.stopPropagation();
            await fetch("/Home/MarkAllNotificationsRead", { method: "POST" });
            await refreshNotificationsAndCart(false);
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        bindAjaxAddToCartForms();
        bindMarkAllRead();
        refreshNotificationsAndCart(false);
        setInterval(() => refreshNotificationsAndCart(false), 15000);
    });

    window.NazaraCafe = {
        showLuxuryToast,
        refreshNotificationsAndCart
    };
})();