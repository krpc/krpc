import krpc

conn = krpc.connect(name="Disable")
ksa = conn.ksa
# [docs]
window = ksa.UI.add_window("Controls")
widgets = [
    window.add_slider("Throttle"),
    window.add_toggle("Engine"),
    window.add_button("Done"),
]
for widget in widgets:
    if isinstance(widget, ksa.InputWidget):
        widget.enabled = False
# [/docs]
print([widget.enabled for widget in widgets])
