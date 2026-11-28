// Small UI helpers that Blazor does not provide on its own.
window.catalog = {
  // After the category changes: scroll the product list to the top and, on phones (where the categories
  // are a horizontal row), scroll that row so the selected category is visible.
  showSelectedCategory() {
    const list = document.querySelector(".product-list");
    if (list) list.scrollTop = 0;

    const row = document.querySelector(".category-list");
    const active = row && row.querySelector(".category.active");
    if (active && row.scrollWidth > row.clientWidth) {
      row.scrollLeft = active.offsetLeft - row.offsetLeft - (row.clientWidth - active.offsetWidth) / 2;
    }
  },

  // After the search or a filter changes: the results start at the top of the list.
  scrollListToTop() {
    const list = document.querySelector(".product-list");
    if (list) list.scrollTop = 0;
  }
};
