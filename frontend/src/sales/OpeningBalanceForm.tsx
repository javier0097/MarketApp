import { useId, useRef, useState, type SubmitEvent } from "react";
import { Anchor, Group, NumberInput, Text } from "@mantine/core";
import {
  getErrorMessage,
  unexpectedErrorMessage,
  ValidationError,
} from "../api/errors.ts";
import {
  saveOpeningBalance,
  type OpeningBalanceResponse,
} from "../api/openingBalances.ts";
import { formatMoney, fromThousandths, toThousandths } from "../lib/money.ts";

function OpeningBalanceForm({
  balance,
  readOnly,
  onSaved,
}: {
  balance: OpeningBalanceResponse;
  readOnly: boolean;
  onSaved: (balance: OpeningBalanceResponse) => void;
}) {
  const [editing, setEditing] = useState(false);
  const [amount, setAmount] = useState<number | string>("");
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const inputId = useId();
  const amountInputRef = useRef<HTMLInputElement>(null);

  function startEditing() {
    setAmount(
      balance.amount === null ? "" : fromThousandths(balance.amount).toFixed(2),
    );
    setError(null);
    setEditing(true);
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving) {
      return;
    }

    setError(null);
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
        const { amount: amountErrors, date: dateErrors } = error.errors;
        setError(
          amountErrors?.[0] ?? dateErrors?.[0] ?? unexpectedErrorMessage,
        );
      } else {
        setError(getErrorMessage(error));
      }
      amountInputRef.current?.focus();
    } finally {
      setSaving(false);
    }
  }

  if (!editing) {
    return (
      <Text size="sm">
        Saldo inicial:{" "}
        {balance.amount === null
          ? "no registrado"
          : formatMoney(balance.amount)}
        {!readOnly && (
          <>
            {" "}
            ·{" "}
            <Anchor
              underline="always"
              component="button"
              type="button"
              inherit
              onClick={startEditing}
            >
              {balance.amount === null ? "Registrar" : "Editar"}
            </Anchor>
          </>
        )}
      </Text>
    );
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <Group gap="xs" justify="flex-end" wrap="nowrap">
        <Text component="label" htmlFor={inputId} size="sm">
          Saldo inicial:
        </Text>
        <NumberInput
          id={inputId}
          ref={amountInputRef}
          autoFocus
          size="xs"
          w={110}
          styles={{ input: { fontSize: "var(--mantine-font-size-sm)" } }}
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
            setError(null);
          }}
          onFocus={(event) => event.currentTarget.select()}
          onBlur={() =>
            setAmount((current) =>
              current === "" ? current : Number(current).toFixed(2),
            )
          }
          onKeyDown={(event) => {
            if (event.key === "Escape" && !saving) {
              setEditing(false);
            }
          }}
          error={error !== null}
        />
        <Text span size="sm">
          ·
        </Text>
        <Anchor
          underline="always"
          component="button"
          type="submit"
          size="sm"
          disabled={saving}
        >
          Guardar
        </Anchor>
      </Group>
      {error !== null && (
        <Text size="sm" c="red">
          {error}
        </Text>
      )}
    </form>
  );
}

export default OpeningBalanceForm;
