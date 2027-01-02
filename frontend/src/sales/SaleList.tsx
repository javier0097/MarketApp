import { useEffect, useRef, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Group,
  Loader,
  Stack,
  Table,
  Text,
  TextInput,
} from "@mantine/core";
import { getErrorMessage } from "../api/errors.ts";
import {
  getOpeningBalance,
  type OpeningBalanceResponse,
} from "../api/openingBalances.ts";
import { getSales, type SaleResponse } from "../api/sales.ts";
import { formatShortDate, today } from "../lib/dates.ts";
import { formatQuantity } from "../lib/inventory.ts";
import { formatMoney } from "../lib/money.ts";
import {
  closingBalance,
  formatRegistered,
  paymentText,
  totalsByPaymentMethod,
  totalSold,
} from "../lib/sales.ts";
import OpeningBalanceForm from "./OpeningBalanceForm.tsx";
import VoidSaleModal from "./VoidSaleModal.tsx";

// Tied to the date it was loaded for, so nothing is shown under another date while the next one loads
type LoadedDay =
  | {
      date: string;
      sales: SaleResponse[];
      openingBalance: OpeningBalanceResponse;
    }
  | { date: string; error: string };

function SaleList() {
  const [dateText, setDateText] = useState(today);
  const [selectedDate, setSelectedDate] = useState(today);
  const [loaded, setLoaded] = useState<LoadedDay | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    async function loadDay() {
      try {
        const [sales, openingBalance] = await Promise.all([
          getSales(selectedDate, controller.signal),
          getOpeningBalance(selectedDate, controller.signal),
        ]);
        setLoaded({ date: selectedDate, sales, openingBalance });
      } catch (error) {
        if (!controller.signal.aborted) {
          setLoaded({ date: selectedDate, error: getErrorMessage(error) });
        }
      }
    }

    loadDay();
    return () => controller.abort();
  }, [selectedDate]);

  function updateOpeningBalance(openingBalance: OpeningBalanceResponse) {
    setLoaded((current) =>
      current !== null &&
      "sales" in current &&
      current.date === openingBalance.date
        ? { ...current, openingBalance }
        : current,
    );
  }

  function updateSale(updated: SaleResponse) {
    setLoaded((current) =>
      current !== null && "sales" in current
        ? {
            ...current,
            sales: current.sales.map((sale) =>
              sale.id === updated.id ? updated : sale,
            ),
          }
        : current,
    );
  }

  const dateError =
    dateText === ""
      ? "Complete la fecha para ver sus ventas."
      : dateText > today()
        ? "La fecha no puede ser posterior a hoy."
        : undefined;

  const current = loaded?.date === selectedDate ? loaded : null;
  const sales = current !== null && "sales" in current ? current.sales : [];

  return (
    <Stack gap="lg">
      <Group justify="space-between" align="flex-start">
        <TextInput
          type="date"
          label="Fecha de la venta"
          max={today()}
          value={dateText}
          onChange={(event) => {
            const value = event.currentTarget.value;
            setDateText(value);
            if (value !== "" && value <= today()) {
              setSelectedDate(value);
            }
          }}
          error={dateError}
          w={220}
        />
        {current !== null && "sales" in current && (
          <SaleSummary
            key={current.date}
            sales={current.sales}
            openingBalance={current.openingBalance}
            openingBalanceReadOnly={dateError !== undefined}
            onOpeningBalanceSaved={updateOpeningBalance}
          />
        )}
      </Group>
      {current === null ? (
        <Loader />
      ) : "error" in current ? (
        <Alert color="red">{current.error}</Alert>
      ) : sales.length === 0 ? (
        selectedDate === today() ? (
          <Stack gap="md" align="flex-start">
            <Text>
              Todavía no se registraron ventas hoy. Aquí aparecen las ventas del
              día con sus productos, su pago y su total.
            </Text>
            <Button component="a" href="/ventas/registrar">
              Registrar venta
            </Button>
          </Stack>
        ) : (
          <Text>No hay ventas en la fecha elegida.</Text>
        )
      ) : (
        <SaleTable sales={sales} onSaleVoided={updateSale} />
      )}
    </Stack>
  );
}

function SaleSummary({
  sales,
  openingBalance,
  openingBalanceReadOnly,
  onOpeningBalanceSaved,
}: {
  sales: SaleResponse[];
  openingBalance: OpeningBalanceResponse;
  openingBalanceReadOnly: boolean;
  onOpeningBalanceSaved: (openingBalance: OpeningBalanceResponse) => void;
}) {
  const validSales = sales.filter((sale) => !sale.isVoided);
  const methodTotals = totalsByPaymentMethod(validSales);

  return (
    <Box ta="right">
      <Text size="sm">
        {validSales.length} {validSales.length === 1 ? "venta" : "ventas"} el{" "}
        {formatShortDate(openingBalance.date)} ·{" "}
        <Text span inherit fw={700}>
          Total vendido: {formatMoney(totalSold(validSales))}
        </Text>
      </Text>
      {methodTotals !== null && (
        <>
          <Text size="sm" c="gray.7">
            Efectivo: {formatMoney(methodTotals.cash)}
          </Text>
          <Text size="sm" c="gray.7">
            QR: {formatMoney(methodTotals.qr)}
          </Text>
        </>
      )}
      <OpeningBalanceForm
        key={openingBalanceReadOnly ? "read-only" : "editable"}
        balance={openingBalance}
        readOnly={openingBalanceReadOnly}
        onSaved={onOpeningBalanceSaved}
      />
      {openingBalance.amount !== null && (
        <Text size="sm" fw={700}>
          Saldo final:{" "}
          {formatMoney(closingBalance(openingBalance.amount, validSales))}
        </Text>
      )}
    </Box>
  );
}

function SaleTable({
  sales,
  onSaleVoided,
}: {
  sales: SaleResponse[];
  onSaleVoided: (sale: SaleResponse) => void;
}) {
  const [saleToVoid, setSaleToVoid] = useState<SaleResponse | null>(null);
  const voidButtonRef = useRef<HTMLButtonElement>(null);

  return (
    <>
      <Table striped verticalSpacing="sm">
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Venta</Table.Th>
            <Table.Th>Registrada</Table.Th>
            <Table.Th>Productos</Table.Th>
            <Table.Th>Pago</Table.Th>
            <Table.Th>Nota</Table.Th>
            <Table.Th ta="right">Total</Table.Th>
            <Table.Th />
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {sales.map((sale) => (
            <Table.Tr
              key={sale.id}
              c={sale.isVoided ? "dimmed" : undefined}
              td={sale.isVoided ? "line-through" : undefined}
              style={{ verticalAlign: "top" }}
            >
              <Table.Td>#{sale.id}</Table.Td>
              <Table.Td style={{ whiteSpace: "nowrap" }}>
                {formatRegistered(sale)}
              </Table.Td>
              <Table.Td miw={320}>
                <Stack gap="xs">
                  {sale.lines.map((line) => (
                    <Group
                      key={line.movementId}
                      justify="space-between"
                      align="flex-start"
                      wrap="nowrap"
                    >
                      <Box style={{ overflowWrap: "anywhere" }}>
                        <Text size="sm">
                          {formatQuantity(line.quantity)} × {line.productName}
                        </Text>
                        <Text size="xs" c="dimmed">
                          {line.productCode}
                        </Text>
                      </Box>
                      <Text size="sm" style={{ whiteSpace: "nowrap" }}>
                        {formatMoney(line.amount)}
                      </Text>
                    </Group>
                  ))}
                </Stack>
              </Table.Td>
              <Table.Td>{paymentText(sale)}</Table.Td>
              <Table.Td style={{ overflowWrap: "anywhere" }}>
                {sale.note}
              </Table.Td>
              <Table.Td ta="right" fw={700} style={{ whiteSpace: "nowrap" }}>
                {formatMoney(sale.total)}
              </Table.Td>
              <Table.Td ta="right">
                {!sale.isVoided && (
                  <Button
                    variant="subtle"
                    color="red"
                    size="xs"
                    onClick={(event) => {
                      voidButtonRef.current = event.currentTarget;
                      setSaleToVoid(sale);
                    }}
                  >
                    Anular
                  </Button>
                )}
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
      {saleToVoid !== null && (
        <VoidSaleModal
          sale={saleToVoid}
          onVoided={(sale) => {
            setSaleToVoid(null);
            onSaleVoided(sale);
          }}
          onCancel={() => {
            setSaleToVoid(null);
            voidButtonRef.current?.focus();
          }}
        />
      )}
    </>
  );
}

export default SaleList;
