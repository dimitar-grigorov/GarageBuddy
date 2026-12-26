// The Swedish format is year-month-day.
const time = value => new Date(value).toLocaleString('sv-SE', { dateStyle: 'short', timeStyle: 'short' });
document.querySelectorAll('time').forEach(element => { element.textContent = time(element.dateTime); });

// Tables that are already in the page: only searching, sorting and paging in the browser.
$('table[data-table]').DataTable({ order: [] });

// Long tables: the server sends one page at a time.
function serverTable(selector, columns) {
  const table = document.querySelector(selector);
  if (!table) {
    return;
  }

  $(table).DataTable({
    serverSide: true,
    ordering: false,
    lengthMenu: [10, 25, 50, 100],
    ajax: {
      url: table.dataset.list,
      data: d => ({ draw: d.draw, skip: d.start, take: d.length, search: d.search.value }),
    },
    columns: columns(table.dataset),
  });
}

const text = $.fn.dataTable.render.text();
const active = value => `<span class="badge ${value ? 'bg-success' : 'bg-danger'}">${value ? 'Active' : 'Inactive'}</span>`;

serverTable('#brandTable', links => [
  { data: 'name', render: text },
  { data: 'createdAt', render: time },
  { data: 'isActive', render: active },
  { data: 'id', render: id => `<a class="btn btn-primary" href="${links.edit}/${id}">Edit</a>` },
  { data: 'id', render: id => `<a class="btn btn-info" href="${links.models}?brandId=${id}">Models</a>` },
]);

serverTable('#brandModelTable', links => [
  { data: 'brandName', render: text },
  { data: 'name', render: text },
  { data: 'createdAt', render: time },
  { data: 'isActive', render: active },
  { data: 'id', render: id => `<a class="btn btn-primary" href="${links.edit}/${id}">Edit</a>` },
]);
