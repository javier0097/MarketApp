import { Box, NavLink, Stack, Text } from "@mantine/core";

const groups = [
  {
    name: "Productos",
    entries: [
      { label: "Nuevo producto", href: "/" },
      { label: "Productos", href: "/productos" },
    ],
  },
  {
    name: "Ventas",
    entries: [
      { label: "Registrar venta", href: "/ventas/registrar" },
      { label: "Ventas", href: "/ventas" },
    ],
  },
  {
    name: "Inventario",
    entries: [
      { label: "Ingresar stock", href: "/inventario/ingresar" },
      { label: "Movimientos de inventario", href: "/inventario/movimientos" },
      { label: "Fraccionar paquete", href: "/inventario/fraccionar" },
    ],
  },
];

function NavigationMenu() {
  // An edit screen has no entry of its own: it marks the list it is opened from
  const openHref = window.location.pathname.replace(/\/\d+\/editar$/, "");

  return (
    <Stack
      component="nav"
      aria-label="Menú"
      gap="lg"
      w={230}
      h="100vh"
      px="sm"
      py="xl"
      pos="sticky"
      top={0}
      style={{
        flexShrink: 0,
        overflowY: "auto",
        borderRight: "1px solid var(--mantine-color-default-border)",
      }}
    >
      {groups.map((group) => (
        <Box key={group.name}>
          <Text size="sm" fw={700} c="dimmed" px="sm" mb="xs">
            {group.name}
          </Text>
          {group.entries.map((entry) => {
            const open = entry.href === openHref;
            return (
              <NavLink
                key={entry.href}
                href={entry.href}
                label={entry.label}
                active={open}
                aria-current={open ? "page" : undefined}
              />
            );
          })}
        </Box>
      ))}
    </Stack>
  );
}

export default NavigationMenu;
