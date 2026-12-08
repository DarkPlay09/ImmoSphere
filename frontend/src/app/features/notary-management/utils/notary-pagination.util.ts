// ==========================================
// RÉSULTAT DE LA PAGINATION
// ==========================================

export interface NotaryPage<T> {
  items: readonly T[];

  page: number;

  pageSize: number;

  pageCount: number;

  totalItems: number;

  firstItem: number;

  lastItem: number;
}

// ==========================================
// PAGINATION GÉNÉRIQUE
// ==========================================

export function paginateNotaryItems<T>(
  items: readonly T[],

  requestedPage: number,

  pageSize: number,

  defaultPageSize = 8,
): NotaryPage<T> {
  const safeDefaultPageSize =
    Number.isSafeInteger(defaultPageSize) && defaultPageSize > 0 ? defaultPageSize : 8;

  const safePageSize =
    Number.isFinite(pageSize) && pageSize >= 1 ? Math.floor(pageSize) : safeDefaultPageSize;

  const totalItems = items.length;

  const pageCount = Math.ceil(totalItems / safePageSize);

  const normalizedPage = Number.isFinite(requestedPage)
    ? Math.max(1, Math.floor(requestedPage))
    : 1;

  const page = Math.min(
    normalizedPage,

    Math.max(1, pageCount),
  );

  const start = (page - 1) * safePageSize;

  const visibleItems = items.slice(
    start,

    start + safePageSize,
  );

  return {
    items: visibleItems,

    page,

    pageSize: safePageSize,

    pageCount,

    totalItems,

    firstItem: visibleItems.length > 0 ? start + 1 : 0,

    lastItem: visibleItems.length > 0 ? start + visibleItems.length : 0,
  };
}
