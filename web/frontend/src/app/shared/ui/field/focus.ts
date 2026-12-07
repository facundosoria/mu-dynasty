/** Whether a `focusout` means that the focus left the element, not that it moved inside. */
export function leftElement(event: FocusEvent): boolean {
  const next = event.relatedTarget;
  return !(next instanceof Node && (event.currentTarget as Node).contains(next));
}
