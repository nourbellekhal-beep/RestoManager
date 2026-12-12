(function () {
    const form = document.getElementById("pos-form");
    if (!form) return;

    const vat = Number(form.dataset.vat || "0");
    const cart = new Map();
    const linesHost = document.getElementById("pos-lines");
    const cartHost = document.getElementById("cart-lines");
    const money = (value) =>
        new Intl.NumberFormat("fr-FR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value) + " DH";
    const round = (value) => Math.round((value + Number.EPSILON) * 100) / 100;

    function render() {
        cartHost.innerHTML = "";
        if (cart.size === 0) {
            cartHost.innerHTML = '<p class="text-muted mb-0">Aucun article.</p>';
        } else {
            cart.forEach((item, id) => {
                const row = document.createElement("div");
                row.className = "cart-row";

                const info = document.createElement("div");
                const title = document.createElement("strong");
                title.textContent = item.name;
                const note = document.createElement("input");
                note.className = "form-control form-control-sm mt-1";
                note.placeholder = "Note : sans oignon, bien cuit…";
                note.value = item.notes || "";
                note.addEventListener("input", () => { item.notes = note.value; });
                info.append(title, note);

                const qty = document.createElement("div");
                qty.className = "qty-box";
                const minus = document.createElement("button");
                minus.type = "button";
                minus.className = "qty-btn";
                minus.textContent = "−";
                minus.addEventListener("click", () => change(id, -1));
                const count = document.createElement("span");
                count.className = "amount";
                count.textContent = String(item.qty);
                const plus = document.createElement("button");
                plus.type = "button";
                plus.className = "qty-btn";
                plus.textContent = "+";
                plus.addEventListener("click", () => change(id, 1));
                qty.append(minus, count, plus);

                const total = document.createElement("strong");
                total.className = "amount";
                total.textContent = money(item.qty * item.price);

                row.append(info, qty, total);
                cartHost.appendChild(row);
            });
        }
        updateTotals();
        updateMode();
    }

    function change(id, delta) {
        const item = cart.get(id);
        if (!item) return;
        const next = item.qty + delta;
        if (next <= 0) cart.delete(id);
        else if (next > item.stock) return;
        else item.qty = next;
        render();
    }

    function updateTotals() {
        let sub = 0;
        cart.forEach((item) => { sub += item.qty * item.price; });
        sub = round(sub);
        const promo = document.getElementById("promo");
        const option = promo.options[promo.selectedIndex];
        const percent = Number(option?.dataset.percent || "0");
        const discount = round(sub * percent / 100);
        const taxable = round(sub - discount);
        const tax = round(taxable * vat);
        const total = round(taxable + tax);
        document.getElementById("sum-sub").textContent = money(sub);
        document.getElementById("sum-discount").textContent = money(discount);
        document.getElementById("sum-tax").textContent = money(tax);
        document.getElementById("sum-total").textContent = money(total);
        form.dataset.total = String(total);

        const choice = form.querySelector("input[name='PaymentChoice']:checked")?.value;
        const tendered = Number(document.getElementById("tendered").value || "0");
        const cashDue = choice === "Mixed"
            ? Number(document.getElementById("cash-part").value || "0")
            : total;
        const change = choice === "Card" || choice === "Later" ? 0 : Math.max(0, tendered - cashDue);
        document.getElementById("change-label").textContent = "Monnaie à rendre : " + money(change);
    }

    function updateMode() {
        const choice = form.querySelector("input[name='PaymentChoice']:checked")?.value;
        document.getElementById("cash-fields").hidden = choice === "Card" || choice === "Later";
        document.getElementById("mixed-fields").hidden = choice !== "Mixed";
        const type = form.querySelector("input[name='OrderType']:checked")?.value;
        document.getElementById("table").required = type === "DineIn";
    }

    document.querySelectorAll(".cat-card").forEach((button) => {
        button.addEventListener("click", () => {
            document.querySelectorAll(".cat-card").forEach((item) => item.classList.remove("active"));
            button.classList.add("active");
            filterDishes();
        });
    });

    document.getElementById("dish-search").addEventListener("input", filterDishes);

    function filterDishes() {
        const category = document.querySelector(".cat-card.active")?.dataset.category || "all";
        const term = document.getElementById("dish-search").value.trim().toLowerCase();
        document.querySelectorAll(".dish-card").forEach((card) => {
            const categoryOk = category === "all" || card.dataset.category === category;
            const textOk = !term || (card.dataset.search || "").includes(term);
            card.hidden = !(categoryOk && textOk);
        });
    }

    document.querySelectorAll(".dish-card").forEach((card) => {
        const input = card.querySelector(".qty-input");
        card.querySelectorAll("[data-step]").forEach((button) => {
            button.addEventListener("click", () => {
                const stock = Number(card.dataset.stock || "0");
                let value = Number(input.value || "1") + Number(button.dataset.step);
                if (value < 1) value = 1;
                if (value > stock) value = Math.max(stock, 1);
                input.value = String(value);
            });
        });

        card.querySelector(".add-dish")?.addEventListener("click", () => {
            if (card.classList.contains("is-out")) return;
            const id = Number(card.dataset.id);
            const stock = Number(card.dataset.stock || "0");
            const add = Number(input.value || "1");
            const current = cart.get(id);
            const next = (current?.qty || 0) + add;
            if (next > stock) {
                alert("Stock insuffisant pour " + card.dataset.name + ".");
                return;
            }
            cart.set(id, {
                name: card.dataset.name,
                price: Number(card.dataset.price),
                stock,
                qty: next,
                notes: current?.notes || ""
            });
            input.value = "1";
            render();
        });
    });

    document.getElementById("clear-cart").addEventListener("click", () => {
        cart.clear();
        render();
    });

    form.addEventListener("input", updateTotals);
    form.addEventListener("change", () => {
        updateTotals();
        updateMode();
    });

    form.addEventListener("submit", (event) => {
        if (cart.size === 0) {
            event.preventDefault();
            alert("Ajoutez au moins un plat.");
            return;
        }
        linesHost.innerHTML = "";
        let index = 0;
        cart.forEach((item, id) => {
            hidden("Lines[" + index + "].DishId", id);
            hidden("Lines[" + index + "].Quantity", item.qty);
            hidden("Lines[" + index + "].Notes", item.notes || "");
            index += 1;
        });
    });

    function hidden(name, value) {
        const input = document.createElement("input");
        input.type = "hidden";
        input.name = name;
        input.value = value;
        linesHost.appendChild(input);
    }

    const restore = document.getElementById("pos-restore");
    if (restore?.textContent) {
        try {
            JSON.parse(restore.textContent).forEach((line) => {
                const card = document.querySelector('.dish-card[data-id="' + line.dishId + '"]');
                if (!card) return;
                cart.set(line.dishId, {
                    name: card.dataset.name,
                    price: Number(card.dataset.price),
                    stock: Number(card.dataset.stock),
                    qty: line.quantity,
                    notes: line.notes || ""
                });
            });
        } catch {
            /* le panier reste vide si la reprise est illisible */
        }
    }

    render();
})();
