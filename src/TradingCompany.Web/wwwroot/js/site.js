(() => {
    const loadingBar = document.getElementById("globalLoadingBar");

    document.querySelectorAll("form.js-track-loading").forEach(form => {
        form.addEventListener("submit", () => {
            if (loadingBar) {
                loadingBar.classList.remove("d-none");
            }
        });
    });

    document.querySelectorAll("a.js-track-link").forEach(link => {
        link.addEventListener("click", () => {
            if (loadingBar) {
                loadingBar.classList.remove("d-none");
            }
        });
    });

    const itemsBody = document.getElementById("orderItemsBody");
    const addBtn = document.getElementById("addOrderItemBtn");
    const rowTemplate = document.getElementById("orderItemRowTemplate");

    if (!itemsBody || !addBtn || !rowTemplate) {
        return;
    }

    const reindexRows = () => {
        const rows = itemsBody.querySelectorAll("tr.order-item-row");
        rows.forEach((row, index) => {
            row.querySelectorAll("input, select").forEach(input => {
                const explicitField = input.getAttribute("data-field");
                if (explicitField) {
                    input.name = `EditForm.Items[${index}].${explicitField}`;
                } else if (input.name) {
                    input.name = input.name.replace(/EditForm\.Items\[\d+\]/, `EditForm.Items[${index}]`);
                }
            });
        });
    };

    addBtn.addEventListener("click", () => {
        const clone = rowTemplate.content.cloneNode(true);
        itemsBody.appendChild(clone);
        reindexRows();
    });

    itemsBody.addEventListener("click", event => {
        const removeButton = event.target.closest(".js-remove-item");
        if (!removeButton) {
            return;
        }

        const rows = itemsBody.querySelectorAll("tr.order-item-row");
        if (rows.length <= 1) {
            alert("Замовлення повинно містити принаймні одну товарну позицію.");
            return;
        }

        removeButton.closest("tr.order-item-row")?.remove();
        reindexRows();
    });
})();
