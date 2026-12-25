import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { Box, Flex, MantineProvider } from "@mantine/core";
import "@fontsource-variable/atkinson-hyperlegible-next";
import "@mantine/core/styles.css";
import App from "./App.tsx";
import NavigationMenu from "./components/NavigationMenu.tsx";
import { theme } from "./theme.ts";

if (window.location.pathname === "/") {
  window.history.replaceState(null, "", "/ventas/registrar");
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <MantineProvider theme={theme}>
      <Flex align="flex-start">
        <NavigationMenu />
        <Box flex={1} miw={0}>
          <App />
        </Box>
      </Flex>
    </MantineProvider>
  </StrictMode>,
);
