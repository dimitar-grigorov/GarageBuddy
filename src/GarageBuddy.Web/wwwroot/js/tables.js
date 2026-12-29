// After a change the list opens where it was: the same page, the same search. Until the browser is closed.
const place = location.pathname + location.search;
const remembered = {
  stateSave: true,
  stateSaveCallback: (_, state) => sessionStorage.setItem(place, JSON.stringify(state)),
  stateLoadCallback: () => JSON.parse(sessionStorage.getItem(place)),
};

// Tables that are already in the page: only searching, sorting and paging in the browser.
$('table[data-table]').DataTable({ order: [], columnDefs: [{ targets: -1, orderable: false }], ...remembered });

// Long tables: the server sends one page at a time.
function serverTable(selector, columns) {
  const table = document.querySelector(selector);
  if (!table) {
    return;
  }

  // Instead of the technical message of DataTables, which also says nothing when there is no connection.
  $(table).on('xhr.dt', (_, settings, answer, request) => {
    if (answer) {
      return false;
    }

    if (request.status === 401) {
      // The refreshed page asks for the login.
      location.reload();
    } else {
      const columnCount = table.tHead.rows[0].cells.length;
      settings.nTBody.innerHTML = `<tr><td colspan="${columnCount}" class="dataTables_empty text-danger">The list could not be loaded. Check the connection and try again.</td></tr>`;
    }

    return true;
  });

  $(table).DataTable({
    ...remembered,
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

// How a value looks in its cell. For a time this is formatTime from site.js.
const text = $.fn.dataTable.render.text();
const active = value => `<span class="badge ${value ? 'bg-success' : 'bg-danger'}">${value ? 'Active' : 'Deactivated'}</span>`;

serverTable('#brandTable', links => [
  { data: 'name', render: text },
  { data: 'createdAt', render: formatTime },
  { data: 'isActive', render: active },
  {
    data: 'id',
    render: id => `<div class="d-flex flex-column flex-md-row gap-1">
      <a class="btn btn-info" href="${links.models}?brandId=${id}">Models</a>
      <a class="btn btn-primary" href="${links.edit}/${id}" data-dialog="true">Edit</a></div>`,
  },
]);

serverTable('#brandModelTable', links => [
  { data: 'brandName', render: text },
  { data: 'name', render: text },
  { data: 'createdAt', render: formatTime },
  { data: 'isActive', render: active },
  { data: 'id', render: id => `<a class="btn btn-primary" href="${links.edit}/${id}" data-dialog="true">Edit</a>` },
]);
