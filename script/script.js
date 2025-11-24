let cart = [];
let cartVisible = false;
//The url for the actual site
const API_BASE = "http://localhost:5114";

//Replace with the real auth LATER. --later edit: Replaced
//const DEV_USER_ID = "a30c50ff-7044-48b5-ad7e-9064dcc40e78";

const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
const fmtDate = (s) => s ? new Date(s).toLocaleString() : "(no date)";



// Wrap fetch for protected endpoints
async function authFetch(url, options = {}) {
    options.headers = { ...(options.headers || {}), ...authHeaders() };
    const resp = await fetch(url, options);
    if (resp.status === 401) {
        // Not logged in / token expired
        window.location.href = "login.html";
    }
    return resp;
}


async function fetchOrders() {
    const resp = await authFetch(`${API_BASE}/api/orders/me`);
    if (!resp.ok) throw new Error(`Orders fetch ${resp.status}`);
    return await resp.json();
}

//Fully updated render to display list
async function renderOrders() {
    const host = document.getElementById("orders");
    if (!host) return;

    host.textContent = "Loading...";
    try {
        const resp = await authFetch(`${API_BASE}/api/orders/me`);
        if (!resp.ok) throw new Error(`Orders fetch ${resp.status}`);
        const orders = await resp.json();

        if (!orders.length) {
            host.innerHTML = `<p>No orders yet. <a href="index.html">Start shopping →</a></p>`;
            return;
        }

        host.innerHTML = "";
        orders.forEach(o => {
            const items = o.items ?? o.orderItems ?? [];
            const card = document.createElement("div");
            card.className = "order-card";
            card.style.cssText = "border:1px solid #e5e7eb;border-radius:12px;padding:16px;margin:12px 0;background:#fff;";
            card.innerHTML = `
        <div style="display:flex;justify-content:space-between;gap:12px;flex-wrap:wrap;">
          <div><strong>Order #${o.id}</strong></div>
          <div>${fmtDate(o.placedAt ?? o.orderDate ?? o.createdAt)}</div>
          <div><span style="padding:4px 10px;border-radius:999px;background:#eef2ff;">${o.status ?? "Completed"}</span></div>
          <div style="font-weight:700">${money.format(Number(o.total ?? o.totalAmount ?? 0))}</div>
        </div>
        <hr style="margin:12px 0;border:none;border-top:1px solid #eee;">
        <ul style="list-style:none;padding:0;margin:0;display:grid;gap:8px;">
          ${items.map(i => `
            <li style="display:flex;justify-content:space-between;gap:12px;">
              <span>${i.name ?? (i.product?.name ?? "Item")} × ${i.quantity}</span>
              <span>${money.format(Number(i.unitPrice ?? i.price ?? 0))}</span>
            </li>
          `).join("")}
        </ul>
      `;
            host.appendChild(card);
        });
    } catch (e) {
        host.innerHTML = `<p style="color:#b12704">${e.message}</p>`;
    }
}


async function fetchCart() {
    const resp = await authFetch(`${API_BASE}/api/cart`);
    if (!resp.ok) throw new Error(`Cart fetch ${resp.status}`);
    return await resp.json();
}

async function addToCart(name, price, productId) {
    const resp = await fetch(`${API_BASE}/api/cart/add/me`, {
        method: "POST",
        headers: { "Content-Type": "application/json", ...authHeaders() },
        body: JSON.stringify({ productId, quantity: 1 })
    });
    if (!resp.ok) { alert("Failed to add to cart"); return; }
    await renderCart();
}


async function setQuantity(productId, qty) {
    const resp = await fetch(`${API_BASE}/api/cart/set-qty/me`, {
        method: "PUT",
        headers: { "Content-Type": "application/json", ...authHeaders() },
        body: JSON.stringify({ productId, quantity: qty })
    });
    if (!resp.ok) { alert("Failed to update quantity"); return; }
    await renderCart();
}

async function removeItem(productId) {
    const resp = await authFetch(`${API_BASE}/api/cart/${productId}/me`, { method: "DELETE" });
    if (!resp.ok) { alert("Failed to remove item"); return; }
    await renderCart();
}

async function clearCart() {
    await fetch(`${API_BASE}/api/cart/clear/me`, { method: "DELETE", headers: authHeaders() });
    await renderCart();
}

async function renderCart() {
    const items = await fetchCart();

    const cartItems = document.getElementById("cart-items");   // exists on cart.html and index (sidebar)
    const totalElement = document.getElementById("total");        // exists on both
    const countElement = document.getElementById("cart-count");   

    // If the page doesn’t have the cart UI, just bail
    if (!cartItems || !totalElement) return;

    cartItems.innerHTML = "";
    let total = 0;
    let count = 0;

    items.forEach((i) => {
        total += Number(i.unitPrice) * i.quantity;
        count += i.quantity;

        const li = document.createElement("li");
        li.innerHTML = `
      <span>${i.product.name}</span>
      <div class="quantity-controls">
        <button onclick="setQuantity(${i.productId}, ${i.quantity - 1})">-</button>
        <span>${i.quantity}</span>
        <button onclick="setQuantity(${i.productId}, ${i.quantity + 1})">+</button>
      </div>
      <span>$${(Number(i.unitPrice) * i.quantity).toFixed(2)}</span>
      <button onclick="removeItem(${i.productId})">X</button>
    `;
        cartItems.appendChild(li);
    });

    totalElement.textContent = total.toFixed(2);
    if (countElement) countElement.textContent = count; //  guard for cart.html
}


// call renderCart when the page loads (if the cart panel exists)
document.addEventListener("DOMContentLoaded", () => {
    if (document.getElementById("cart-items")) renderCart();
});

async function checkout(ev) {
    if (ev) ev.preventDefault();   // stop any default form submit
    const btn = document.getElementById("checkout");
    if (btn) btn.disabled = true;
    try {
        const items = await fetchCart();
        if (!items.length) { alert("Your cart is empty!"); return; }

        const resp = await authFetch(`${API_BASE}/api/orders/checkout/me`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ paymentMethod: "Card" })
        });
        if (!resp.ok) { alert(`Checkout failed: ${await resp.text()}`); return; }

        const order = await resp.json();
        alert(`Order #${order.id} placed!`);
        document.getElementById("cart-panel")?.classList.add("hidden");
        await renderCart();
    } finally {
        if (btn) btn.disabled = false;
    }
}





function searchProducts() {
  const input = document.getElementById("searchInput").value.toLowerCase();
  const productCards = document.querySelectorAll(".product");

  productCards.forEach(card => {
    const title = card.querySelector("h3").textContent.toLowerCase();
    if (title.includes(input)) {
      card.style.display = "block";
    } else {
      card.style.display = "none";
    }
  });
}

//Added a simple and easy way to import images
const productImages = {
    "Laptop": "images/laptop.jpg",
    "Hoodie": "images/hoodie.jpg",
    "Mug": "images/mug.jpg",
    "Cap": "images/cap.jpg"
};


//Adding a loader that fetches from the API and actually
//transfers resources to the server
async function loadProducts() {
    const grid = document.getElementById("products");
    if (!grid) return;
    grid.textContent = "Loading...";

    try {
        const resp = await fetch(`${API_BASE}/api/products`); // no creds needed
        if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
        const products = await resp.json();

        grid.innerHTML = "";
        products.forEach((p) => {
            const imgSrc = productImages[p.name]
                || "https://placehold.co/180x180?text=" + encodeURIComponent(p.name);

            const card = document.createElement("div");
            card.className = "product";
            card.innerHTML = `
        <img src="${imgSrc}" alt="${p.name}">
        <h3>${p.name}</h3>
        <p class="description">${p.description ?? ""}</p>
        <p class="price">$${Number(p.price).toFixed(2)}</p>
        <button onclick="addToCart('${p.name.replace(/'/g, "\\'")}', ${Number(p.price)}, ${p.id})">
          Add to Cart
        </button>
      `;
            grid.appendChild(card);
        });
    } catch (err) {
        grid.innerHTML = `<p style="color:#b12704">Failed to load products: ${err.message}</p>`;
    }
}




document.addEventListener("DOMContentLoaded", loadProducts);

function toggleCart() {
    const panel = document.getElementById("cart-panel");
    const nowHidden = panel.classList.toggle("hidden");
    if (!nowHidden) renderCart();
}

function logout() { localStorage.removeItem("token"); window.location.href = "login.html"; }
document.addEventListener("DOMContentLoaded", () => {
    const token = localStorage.getItem("token");
    const loginLink = document.getElementById("loginLink");
    const logoutLink = document.getElementById("logoutLink");

    if (token) {
        if (loginLink) loginLink.style.display = "none";
        if (logoutLink) logoutLink.style.display = "";
    } else {
        if (loginLink) loginLink.style.display = "";
        if (logoutLink) logoutLink.style.display = "none";
    }
});




//Updated login with a fetch request 
async function login(event) {
    event.preventDefault();
    const email = document.getElementById("username").value;
    const password = document.getElementById("password").value;

    try {
        const resp = await fetch(`${API_BASE}/api/auth/login`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ email, password })
        });

        const txt = await resp.text();               // get body once
        if (!resp.ok) {                              // fail early with server message if any
            alert(txt || "Login failed");
            return;
        }

        const { token } = JSON.parse(txt);           // parse once
        localStorage.setItem("token", token);

        alert("Login successful");
        window.location.href = "index.html";
    } catch (e) {
        alert(e.message);
    }
}


(function guardProtectedPages() {
    const needsAuth = location.pathname.endsWith("cart.html") || location.pathname.endsWith("orders.html");
    if (needsAuth && !localStorage.getItem("token")) {
        window.location.href = "login.html";
    }
})();

(function authNav() {
    const token = localStorage.getItem("token");
    const login = document.querySelector('a[href="login.html"]');
    const orders = document.querySelector('a[href="orders.html"]');
    const logoutBtn = document.querySelector('#logoutBtn'); 

    if (token) {
        if (login) login.style.display = "none";
        if (orders) orders.style.display = "";
        if (logoutBtn) logoutBtn.style.display = "";
    } else {
        if (login) login.style.display = "";
        if (orders) orders.style.display = "none";
        if (logoutBtn) logoutBtn.style.display = "none";
    }
})();

const authHeaders = () => {
    const t = localStorage.getItem("token");
    return t ? { "Authorization": `Bearer ${t}` } : {};
};
