import { lazy, Suspense } from 'react'
import { Link, Route, Routes } from 'react-router-dom'
import { Button } from '@mantine/core'
import { IconMoodEmpty } from '@tabler/icons-react'
import { EmptyState, PageLoader } from './components/common/FeedbackStates'
import { Layout } from './components/layout/Layout'
import { ProtectedRoute } from './components/layout/ProtectedRoute'
import { ROUTES } from './config/routes'

const ConcertsPage = lazy(() => import('./pages/ConcertsPage'))
const ConcertDetailPage = lazy(() => import('./pages/ConcertDetailPage'))
const LoginPage = lazy(() => import('./pages/LoginPage'))
const RegisterPage = lazy(() => import('./pages/RegisterPage'))
const CheckoutPage = lazy(() => import('./pages/CheckoutPage'))
const MyTicketsPage = lazy(() => import('./pages/MyTicketsPage'))
const StudioPage = lazy(() => import('./pages/StudioPage'))

function NotFoundPage() {
  return (
    <EmptyState
      icon={<IconMoodEmpty size={48} stroke={1.5} />}
      title="Page not found"
      description="The page you are looking for does not exist."
      action={
        <Button component={Link} to={ROUTES.HOME}>
          Back to concerts
        </Button>
      }
    />
  )
}

function App() {
  return (
    <Suspense fallback={<PageLoader />}>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<ConcertsPage />} />
          <Route path={ROUTES.CONCERT_DETAIL} element={<ConcertDetailPage />} />
          <Route path={ROUTES.LOGIN} element={<LoginPage />} />
          <Route path={ROUTES.REGISTER} element={<RegisterPage />} />

          <Route element={<ProtectedRoute />}>
            <Route path={ROUTES.CHECKOUT} element={<CheckoutPage />} />
            <Route path={ROUTES.MY_TICKETS} element={<MyTicketsPage />} />
          </Route>

          <Route element={<ProtectedRoute allowedRoles={['Promoter', 'Admin']} />}>
            <Route path={ROUTES.STUDIO} element={<StudioPage />} />
          </Route>

          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </Suspense>
  )
}

export default App
