import { Routes, Route } from 'react-router-dom';

// Placeholder dashboard route — real feature routes are added module-by-module
// per Plan.md §7.5 (catalog-management-ui, order-management-ui, etc.).
function DashboardPlaceholder() {
  return <h1>Oreel Admin</h1>;
}

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<DashboardPlaceholder />} />
    </Routes>
  );
}
