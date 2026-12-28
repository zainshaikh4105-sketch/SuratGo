/**
 * User Management list (Admin): role, on / off, new password, delete.
 */
const UserModule = (() => {

    const USER_API = "user";
    const ROLES = ["Admin", "User", "Guest"];
    const $table = $("#tblUser");
    let dataTable = null;

    function init() {
        // Ids are used through the row, never written into onclick code.
        $table.on("change", ".js-role", function () { roleUpdate(rowOf(this), this); });
        $table.on("change", ".js-status", function () { lov.confirmStatusToggle(rowOf(this).id, USER_API, this, userGet); });
        $table.on("click", ".js-password", function () { UserPasswordModule.openModal(rowOf(this)); });
        $table.on("click", ".js-delete", function () { lov.genericDelete(rowOf(this).id, USER_API, "User", userGet); });
        userGet();
    }

    const rowOf = element => dataTable.row($(element).closest("tr")).data();
    const isMe = row => row.id === AuthModule.getUser()?.id;

    function userGet() {
        callBaseGetAPI(`${USER_API}/get`, userFill, commonError);
    }

    function actions(row) {
        if (isMe(row)) return `<span class="badge bg-primary-subtle text-primary">You</span>`;
        const password = row.is_guest ? "" : `<button type="button" class="btn btn-link link-info p-0 js-password" title="Set new password" aria-label="Set new password"><i class="fi fi-rr-key"></i></button>`;
        return `<div class="d-flex align-items-center gap-2 justify-content-center">${password}
            <button type="button" class="btn btn-link link-danger p-0 js-delete" title="Delete" aria-label="Delete"><i class="fi fi-rr-trash"></i></button></div>`;
    }

    function roleSelect(row) {
        const options = ROLES.map(role => {
            const blocked = role === "Admin" && row.is_guest;
            return `<option value="${role}" ${role === row.role ? "selected" : ""} ${blocked ? "disabled" : ""}>${role}${blocked ? " (must register first)" : ""}</option>`;
        }).join("");
        return `<select class="form-select form-select-sm js-role" style="width:120px" aria-label="Role of ${escapeHtml(row.name)}" ${isMe(row) ? "disabled" : ""}>${options}</select>`;
    }

    function userFill(data) {
        if (!Array.isArray(data)) { errorToastr("User data not found."); return; }

        if (dataTable) {
            dataTable.clear().rows.add(data).draw(false);
            return;
        }

        dataTable = setDataTable($table, {
            data: data,
            autoWidth: false,
            ordering: false,
            scrollX: true,
            columnDefs: [
                { targets: 0, width: "80px", className: "dt-center" },
                { targets: 7, width: "60px", className: "dt-center" }
            ],
            columns: [
                { data: null, render: actions },
                { data: "name", render: value => `<strong>${escapeHtml(value)}</strong>` },
                { data: "email", render: value => value ? escapeHtml(value) : `<span class="text-secondary">-</span>` },
                { data: "phone", render: value => value ? escapeHtml(value) : `<span class="text-secondary">-</span>` },
                { data: "role", render: (value, type, row) => type === "display" ? roleSelect(row) : value || "" },
                { data: "created_date", render: value => lov.formatDateTime(value) },
                { data: "last_login_date", render: value => value ? lov.formatDateTime(value) : `<span class="text-secondary">Never</span>` },
                {
                    data: "is_active",
                    render: (isActive, type, row) => `
                        <div class="form-check form-switch d-inline-block">
                            <input class="form-check-input js-status" type="checkbox" ${isActive ? "checked" : ""} ${isMe(row) ? "disabled" : ""} aria-label="Active">
                        </div>`
                }
            ],
            initComplete: function () {
                applyColumnFilters(this.api(), { noFilterColumns: [0, 5, 6, 7], selectFilterColumns: [4] });
            }
        });
    }

    /** Asks first; puts the old role back when cancelled or refused. */
    function roleUpdate(row, select) {
        const role = select.value;
        swal({
            title: "Change role?",
            text: `${row.name} will change from ${row.role || "no role"} to ${role}.` + (role === "Admin" ? " An Admin can change everything in this panel." : ""),
            type: "warning",
            showCancelButton: true,
            confirmButtonClass: "btn-danger",
            confirmButtonText: "Yes, change",
            closeOnConfirm: true
        }, function (confirm) {
            if (!confirm) { select.value = row.role; return; }

            callBasePutAPI(`${USER_API}/${encodeURIComponent(row.id)}/role`, { role }, function () {
                successToastr(MessageProvider.format(MessageProvider.UPDATE_SUCCESS, "Role"));
                userGet();
            }, function (error) {
                select.value = row.role;
                commonError(error);
            });
        });
    }

    return { init, userGet };
})();

$(document).ready(function () {
    if (!AuthModule.isAdmin()) return;
    UserModule.init();
});
