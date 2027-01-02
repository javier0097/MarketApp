import type { ReactNode } from "react";
import { Button, Group, Modal, Stack } from "@mantine/core";

type ConfirmModalProps = {
  opened: boolean;
  title: string;
  confirmLabel: string;
  confirmDisabled?: boolean;
  confirming?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
  children: ReactNode;
};

function ConfirmModal({
  opened,
  title,
  confirmLabel,
  confirmDisabled = false,
  confirming = false,
  onConfirm,
  onCancel,
  children,
}: ConfirmModalProps) {
  return (
    <Modal
      opened={opened}
      onClose={confirming ? () => {} : onCancel}
      title={title}
      withCloseButton={false}
      // The screen decides where the focus goes; by default Mantine returns it to the button that opened the modal
      returnFocus={false}
      transitionProps={{ duration: 0 }}
    >
      <Stack gap="lg">
        <div>{children}</div>
        <Group justify="flex-end">
          <Button
            variant="default"
            onClick={onCancel}
            disabled={confirming}
            data-autofocus
          >
            Cancelar
          </Button>
          <Button
            color="red"
            onClick={onConfirm}
            disabled={confirmDisabled}
            loading={confirming}
          >
            {confirmLabel}
          </Button>
        </Group>
      </Stack>
    </Modal>
  );
}

export default ConfirmModal;
