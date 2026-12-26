import { useRef, useState, type SubmitEvent } from "react";
import { Alert, Button, Group, NumberInput, Stack, Text } from "@mantine/core";
import {
  getErrorMessage,
  unexpectedErrorMessage,
  ValidationError,
} from "../api/errors.ts";
import {
  saveOpeningBalance,
  type OpeningBalanceResponse,
} from "../api/openingBalances.ts";
import { formatShortDate } from "../lib/dates.ts";
import { formatMoney, fromThousandths, toThousandths } from "../lib/money.ts";

function OpeningBalanceForm({
  balance,
  onSaved,
}: {
  balance: OpeningBalanceResponse;
  onSaved: (balance: OpeningBalanceResponse) => void;
}) {
  const recorded = balance.amount !== null;
  const [editing, setEditing] = useState(false);
  const [amount, setAmount] = useState<number | string>("");
  const [amountError, setAmountError] = useState<string | null>(null);
  const [generalError, setGeneralError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const amountInputRef = useRef<HTMLInputElement>(null);

  const label = `Saldo inicial del ${formatShortDate(balance.date)}`;

  function startEditing(recordedAmount: number) {
    setAmount(fromThousandths(recordedAmount).toFixed(2));
    setEditing(true);
  }

  function cancelEditing() {
    setAmountError(null);
    setGeneralError(null);
    setEditing(false);
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving) {
      return;
    }

    setAmountError(null);
    setGeneralError(null);
    setSaving(true);
    try {
      const saved = await saveOpeningBalance({
        date: balance.date,
        amount: amount === "" ? null : toThousandths(Number(amount)),
      });
      setEditing(false);
      onSaved(saved);
    } catch (error) {
      if (error instanceof ValidationError) {
        if (error.errors.amount) {
          setAmountError(error.errors.amount[0]);
          amountInputRef.current?.focus();
        } else {
          setGeneralError(error.errors.date?.[0] ?? unexpectedErrorMessage);
        }
      } else {
        setGeneralError(getErrorMessage(error));
      }
    } finally {
      setSaving(false);
    }
  }

  if (balance.amount !== null && !editing) {
    const recordedAmount = balance.amount;
    return (
      <Group>
        <Text>
          {label}:{" "}
          <Text span inherit fw={700}>
            {formatMoney(recordedAmount)}
          </Text>
        </Text>
        <Button
          size="xs"
          variant="default"
          onClick={() => startEditing(recordedAmount)}
        >
          Editar saldo inicial
        </Button>
      </Group>
    );
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <Stack gap="sm">
        {generalError && <Alert color="red">{generalError}</Alert>}
        <NumberInput
          ref={amountInputRef}
          label={label}
          description="El dinero que hay en la caja al empezar el día, antes de la primera venta."
          inputWrapperOrder={["label", "input", "description", "error"]}
          // Keeps the buttons in line with the input when the error appears below it
          inputContainer={(input) => (
            <Group gap="sm">
              {input}
              <Button type="submit" loading={saving}>
                {recorded ? "Guardar cambios" : "Guardar saldo inicial"}
              </Button>
              {recorded && (
                <Button
                  variant="default"
                  onClick={cancelEditing}
                  disabled={saving}
                >
                  Cancelar
                </Button>
              )}
            </Group>
          )}
          autoFocus={recorded}
          leftSection="Bs"
          decimalSeparator=","
          decimalScale={2}
          allowNegative={false}
          // More digits than the API accepts: a barcode scanned here must exceed the limit, not be cut down to a valid amount
          isAllowed={({ value }) => value.split(".")[0].length <= 6}
          hideControls
          value={amount}
          onChange={(value) => {
            setAmount(value);
            setAmountError(null);
          }}
          onBlur={() =>
            setAmount((current) =>
              current === "" ? current : Number(current).toFixed(2),
            )
          }
          error={amountError}
        />
      </Stack>
    </form>
  );
}

export default OpeningBalanceForm;
