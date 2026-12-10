// Common DataTable helper - sare reports yahi use karenge
window.initDataTable = function (selector, options) {
    const defaults = {
        pageLength: 5,
        lengthMenu: [[5, 10, 25, 50, 100, -1], [5, 10, 25, 50, 100, "All"]],
        order: [],
        autoWidth: false,
        columnDefs: [
            { orderable: false, targets: 'no-sort' }
        ],
        language: {
            search: "Search:",
            lengthMenu: "Show _MENU_ records",
            info: "Showing _START_ to _END_ of _TOTAL_ records",
            infoEmpty: "No records to show",
            infoFiltered: "(filtered from _MAX_ total)",
            emptyTable: "No records found matching the filter criteria.",
            zeroRecords: "No matching records found.",
            paginate: { first: "«", last: "»", next: "›", previous: "‹" }
        }
    };

    return $(selector).DataTable($.extend({}, defaults, options || {}));
};

// Auto-init: jis bhi table par class="data-table" hogi, wo apne aap DataTable ban jayegi
$(function () {
    $('table.data-table').each(function () {
        if (!$.fn.DataTable.isDataTable(this)) {
            window.initDataTable(this);
        }
    });
});