import type { ChangeEvent } from 'react'
import { Button, Group, SimpleGrid, Stack, TextInput } from '@mantine/core'
import { hasLength, useForm } from '@mantine/form'
import { IconArrowLeft, IconCreditCard, IconLock } from '@tabler/icons-react'
import {
  formatCardExpiry,
  formatCardNumber,
  formatCvv,
  isValidCardExpiry,
  isValidCardNumber,
  isValidCvv,
} from '../../lib/paymentCard'
import { formatCurrency } from '../../lib/formatters'

interface PaymentFormValues {
  cardholder: string
  cardNumber: string
  expiry: string
  cvv: string
}

export interface PaymentStepProps {
  total: number
  isProcessing: boolean
  onBack: () => void
  onConfirm: () => void
}

export function PaymentStep({ total, isProcessing, onBack, onConfirm }: PaymentStepProps) {
  const form = useForm<PaymentFormValues>({
    mode: 'controlled',
    initialValues: { cardholder: '', cardNumber: '', expiry: '', cvv: '' },
    validate: {
      cardholder: hasLength({ min: 2 }, 'Enter the cardholder name'),
      cardNumber: (value) => (isValidCardNumber(value) ? null : 'Card number must have 16 digits'),
      expiry: (value) => (isValidCardExpiry(value) ? null : 'Enter a valid, non-expired date (MM/YY)'),
      cvv: (value) => (isValidCvv(value) ? null : 'CVV must have 3 digits'),
    },
  })

  /** Binds an input to the form while applying a formatting function on change. */
  const formattedInputProps = (
    field: keyof Omit<PaymentFormValues, 'cardholder'>,
    format: (value: string) => string,
  ) => ({
    ...form.getInputProps(field),
    onChange: (event: ChangeEvent<HTMLInputElement>) =>
      form.setFieldValue(field, format(event.currentTarget.value)),
  })

  return (
    <form onSubmit={form.onSubmit(() => onConfirm())} noValidate>
      <Stack gap="md">
        <TextInput
          label="Cardholder name"
          autoComplete="cc-name"
          required
          disabled={isProcessing}
          {...form.getInputProps('cardholder')}
        />
        <TextInput
          label="Card number"
          placeholder="XXXX XXXX XXXX XXXX"
          inputMode="numeric"
          autoComplete="cc-number"
          leftSection={<IconCreditCard size={16} />}
          required
          disabled={isProcessing}
          {...formattedInputProps('cardNumber', formatCardNumber)}
        />
        <SimpleGrid cols={2}>
          <TextInput
            label="Expiry date"
            placeholder="MM/YY"
            inputMode="numeric"
            autoComplete="cc-exp"
            required
            disabled={isProcessing}
            {...formattedInputProps('expiry', formatCardExpiry)}
          />
          <TextInput
            label="CVV"
            placeholder="123"
            inputMode="numeric"
            autoComplete="cc-csc"
            required
            disabled={isProcessing}
            {...formattedInputProps('cvv', formatCvv)}
          />
        </SimpleGrid>
        <Group justify="space-between">
          <Button variant="default" leftSection={<IconArrowLeft size={16} />} onClick={onBack} disabled={isProcessing}>
            Back
          </Button>
          <Button type="submit" leftSection={<IconLock size={16} />} loading={isProcessing}>
            Pay {formatCurrency(total)}
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
