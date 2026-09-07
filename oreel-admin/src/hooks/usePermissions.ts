import { useAuth } from '../app/providers/AuthProvider';

// Gates UI by permission claims (Plan.md §3.5). Real claim source wires up
// once Identity's RBAC endpoints (feature/identity-rbac-permission-policies) land.
export function usePermissions() {
  const { isAuthenticated } = useAuth();

  const hasPermission = (_permission: string): boolean => {
    return isAuthenticated;
  };

  return { hasPermission };
}
