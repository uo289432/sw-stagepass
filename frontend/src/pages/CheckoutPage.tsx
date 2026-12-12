import { useRef, useState } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { Alert, Button, Card, Grid, Stack, Stepper, Title } from '@mantine/core'
import { IconAlertTriangle, IconArrowLeft } from '@tabler/icons-react'
import { getErrorMessage, isApiError } from '../api'
import { AttendeeStep, type AttendeeDetails } from '../components/checkout/AttendeeStep'
import { ConfirmationStep } from '../components/checkout/ConfirmationStep'
import { OrderSummary } from '../components/checkout/OrderSummary'
import { PaymentStep } from '../components/checkout/PaymentStep'
import { ROUTES, buildConcertDetailPath } from '../config/routes'
import { useAuth } from '../context'
import { useCreateReservation } from '../hooks'
import { createIdempotencyKey } from '../lib/idempotency'
import { isCheckoutState, type CheckoutState, type ReservationDto } from '../types'

const CHECKOUT_STEP = {
  ATTENDEE: 0,
  PAYMENT: 1,
  CONFIRMATION: 2,
} as const

type CheckoutStepValue = (typeof CHECKOUT_STEP)[keyof typeof CHECKOUT_STEP]

/** Errors where retrying the same order cannot succeed and the user should return to the concert. */
const NON_RECOVERABLE_STATUSES = new Set([404, 409, 429])

function CheckoutFlow({ checkout }: { checkout: CheckoutState }) {
  const { user } = useAuth()
  const createReservation = useCreateReservation()
  const [activeStep, setActiveStep] = useState<CheckoutStepValue>(CHECKOUT_STEP.ATTENDEE)
  const [attendee, setAttendee] = useState<AttendeeDetails>({
    fullName: user?.fullName ?? '',
    email: user?.email ?? '',
    phone: '',
    acceptTerms: false,
  })
  const [reservation, setReservation] = useState<ReservationDto | null>(null)
  // One key per order attempt: retries after transient network errors reuse it to prevent duplicate reservations.
  const idempotencyKeyRef = useRef<string | null>(null)

  const total = checkout.zone.price * checkout.quantity
  const error = createReservation.error
  const isNonRecoverable = isApiError(error) && NON_RECOVERABLE_STATUSES.has(error.status)

  const handleAttendeeSubmit = (values: AttendeeDetails) => {
    setAttendee(values)
    setActiveStep(CHECKOUT_STEP.PAYMENT)
  }

  const handleConfirmPayment = () => {
    idempotencyKeyRef.current ??= createIdempotencyKey()
    createReservation.mutate(
      {
        payload: { ticketZoneId: checkout.zone.id, quantity: checkout.quantity },
        idempotencyKey: idempotencyKeyRef.current,
        concertId: checkout.concert.id,
      },
      {
        onSuccess: (created) => {
          setReservation(created)
          setActiveStep(CHECKOUT_STEP.CONFIRMATION)
        },
      },
    )
  }

  return (
    <Grid gap="lg">
      <Grid.Col span={{ base: 12, md: 8 }}>
        <Card withBorder radius="lg" padding="lg" shadow="sm">
          <Stepper active={activeStep} allowNextStepsSelect={false} size="sm">
            <Stepper.Step label="Attendee" description="Contact details">
              <Stack mt="lg">
                <AttendeeStep initialValues={attendee} onSubmit={handleAttendeeSubmit} />
              </Stack>
            </Stepper.Step>

            <Stepper.Step label="Payment" description="Card details" loading={createReservation.isPending}>
              <Stack mt="lg" gap="md">
                {error && (
                  <Alert
                    color="red"
                    variant="light"
                    title={isApiError(error) ? error.title : 'Payment failed'}
                    icon={<IconAlertTriangle size={18} />}
                  >
                    <Stack gap="sm" align="flex-start">
                      {getErrorMessage(error)}
                      {isNonRecoverable && (
                        <Button
                          component={Link}
                          to={buildConcertDetailPath(checkout.concert.id)}
                          size="xs"
                          variant="light"
                          color="red"
                          leftSection={<IconArrowLeft size={14} />}
                        >
                          Back to concert
                        </Button>
                      )}
                    </Stack>
                  </Alert>
                )}
                {!isNonRecoverable && (
                  <PaymentStep
                    total={total}
                    isProcessing={createReservation.isPending}
                    onBack={() => setActiveStep(CHECKOUT_STEP.ATTENDEE)}
                    onConfirm={handleConfirmPayment}
                  />
                )}
              </Stack>
            </Stepper.Step>

            <Stepper.Step label="Confirmation" description="Ticket issued">
              {reservation && <ConfirmationStep reservation={reservation} />}
            </Stepper.Step>
          </Stepper>
        </Card>
      </Grid.Col>

      <Grid.Col span={{ base: 12, md: 4 }}>
        <div style={{ position: 'sticky', top: 80 }}>
          <OrderSummary {...checkout} />
        </div>
      </Grid.Col>
    </Grid>
  )
}

export function CheckoutPage() {
  const location = useLocation()

  // Checkout can only be reached from a concert detail page with a valid ticket selection.
  if (!isCheckoutState(location.state)) {
    return <Navigate to={ROUTES.HOME} replace />
  }

  return (
    <Stack gap="lg">
      <Title order={2}>Checkout</Title>
      <CheckoutFlow checkout={location.state} />
    </Stack>
  )
}

export default CheckoutPage
