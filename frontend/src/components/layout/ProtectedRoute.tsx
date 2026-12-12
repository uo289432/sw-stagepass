import type { ReactNode } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { ROUTES } from '../../config/routes'
import { useAuth } from '../../context'
import type { UserRole } from '../../types'
import { AccessDeniedState } from './AccessDeniedState'

export interface ProtectedRouteProps {
  /** Allowed roles. When omitted, any authenticated user is authorized. */
  allowedRoles?: UserRole[]
  /** Optional children when used as a direct wrapper instead of a parent route. */
  children?: ReactNode
}

export function ProtectedRoute({ allowedRoles, children }: ProtectedRouteProps) {
  const { isAuthenticated, hasRole } = useAuth()
  const location = useLocation()

  if (!isAuthenticated) {
    return <Navigate to={ROUTES.LOGIN} replace state={{ from: location }} />
  }

  if (allowedRoles && allowedRoles.length > 0 && !hasRole(...allowedRoles)) {
    return <AccessDeniedState requiredRoles={allowedRoles} />
  }

  return <>{children ?? <Outlet />}</>
}

export default ProtectedRoute
