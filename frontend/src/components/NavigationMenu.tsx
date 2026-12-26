import { NavLink, Stack } from "@mantine/core";

const entries = [
  { label: "Ver productos", href: "/productos" },
  { label: "Registrar producto", href: "/productos/registrar" },
  { label: "Ingresar mercadería", href: "/inventario/ingresar" },
  { label: "Ver movimientos", href: "/inventario/movimientos" },
  { label: "Registrar venta", href: "/ventas/registrar" },
  { label: "Ver ventas", href: "/ventas" },
  { label: "Fraccionar paquete", href: "/inventario/fraccionar" },
];

function NavigationMenu() {
  return (
    <Stack
      component="nav"
      aria-label="Menú"
      gap={0}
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
      {entries.map((entry) => {
        const open = entry.href === window.location.pathname;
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
    </Stack>
  );
}

export default NavigationMenu;
