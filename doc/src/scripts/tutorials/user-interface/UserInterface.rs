use std::thread;
use std::time::Duration;

use krpc::space_center::SpaceCenter;
use krpc::std_lib::ColorRgba;
use krpc::ui::{Padding, Ui};

fn main() -> krpc::Result<()> {
    let options = krpc::Options::new().name("User Interface Example");
    let conn = krpc::Connection::connect(options)?;
    let canvas = Ui::new(&conn).stock_canvas()?;

    // Get the size of the game window in pixels
    let canvas_rect = canvas.rect_transform()?;
    let screen_size = canvas_rect.size()?;

    // Add a panel to contain the UI elements. The user can drag it
    // around the screen with the mouse.
    let panel = canvas.add_panel(None)?;
    panel.set_draggable(true)?;

    // Position the panel on the left of the screen
    let rect = panel.rect_transform()?;
    rect.set_size([200.0, 120.0])?;
    rect.set_position([110.0 - screen_size[0] / 2.0, 0.0])?;

    // Lay the contents of the panel out in a column
    let layout = panel.add_vertical_layout()?;
    layout.set_padding(&Padding {
        left: 10,
        right: 10,
        top: 10,
        bottom: 10,
    })?;
    layout.set_spacing(6.0)?;

    // Add a button to set the throttle to maximum, with a tooltip shown
    // while the mouse rests on it
    let button = panel.add_button("Full Throttle", None)?;
    button.set_tooltip("Set the throttle to maximum")?;
    let button_layout = button.layout_element()?;
    button_layout.set_preferred_size([-1.0, 30.0])?;

    // Add a slider to set the throttle by hand
    let slider = panel.add_slider(None, None)?;
    let slider_layout = slider.layout_element()?;
    slider_layout.set_preferred_size([-1.0, 20.0])?;

    // Add some text displaying the total engine thrust
    let text = panel.add_text("Thrust: 0 kN", None)?;
    text.set_color(&ColorRgba {
        r: 1.0,
        g: 1.0,
        b: 1.0,
        a: 1.0,
    })?;
    text.set_size(18)?;

    // Set up streams to monitor the button and the slider
    let button_clicked = button.clicked_call().stream()?;
    let slider_changed = slider.changed_call().stream()?;

    let vessel =
        SpaceCenter::new(&conn).active_vessel()?.expect("no vessel");
    let control = vessel.control()?;
    loop {
        // Handle the throttle button being clicked
        if button_clicked.get()? {
            control.set_throttle(1.0)?;
            slider.set_value(1.0)?;
            button.set_clicked(false)?;
        }

        // Handle the user moving the throttle slider
        if slider_changed.get()? {
            let value = slider.value()?;
            control.set_throttle(value)?;
            slider.set_changed(false)?;
        }

        // Update the thrust text
        let thrust = vessel.thrust()?;
        text.set_content(&format!("Thrust: {:.0} kN", thrust / 1000.0))?;

        thread::sleep(Duration::from_secs(1));
    }
}
