
"use strict";

document.addEventListener("DOMContentLoaded", function () {

    // Get HTML elements and verify their actual types.

    const aircraft = document.getElementById("AircraftId");
    const airline = document.getElementById("AirlineId");
    const route = document.getElementById("RouteId");
    const flightStatus = document.getElementById("FlightStatus");

    const departure = document.getElementById("DepartureDateTime");
    const arrival = document.getElementById("ArrivalDateTime");
    const dayOfWeek = document.getElementById("DayOfWeek");

    const checkButton = document.getElementById("checkAvailabilityBtn");
    const result = document.getElementById("availabilityResult");
    const form = document.getElementById("createFlightForm");

    if (!(aircraft instanceof HTMLSelectElement) ||
        !(airline instanceof HTMLSelectElement) ||
        !(route instanceof HTMLSelectElement) ||
        !(flightStatus instanceof HTMLSelectElement) ||
        !(departure instanceof HTMLInputElement) ||
        !(arrival instanceof HTMLInputElement) ||
        !(dayOfWeek instanceof HTMLSelectElement) ||
        !(checkButton instanceof HTMLButtonElement) ||
        !(result instanceof HTMLDivElement) ||
        !(form instanceof HTMLFormElement)) {

        console.error("One or more Create Flight elements were not found or have an unexpected type.");
        return;
    }

    const checkUrl = form.dataset.checkUrl;

    if (!checkUrl) {
        console.error("Availability check URL is missing.");
        return;
    }

    let availabilityConfirmed = false;
    let requestNumber = 0;

    /**
     * @param {string} message
     * @param {"success" | "warning" | "danger" | "info"} [messageType]
     */
    function showMessage(message, messageType = "warning") {

        result.className = "alert alert-" + messageType + " mt-3";
        result.textContent = message;
        result.style.display = "block";
    }

    // Reset availability confirmation.

    function resetAvailability() {

        availabilityConfirmed = false;
        requestNumber++;

        result.style.display = "none";
        result.textContent = "";
    }

    // Update day of week from departure date.

    function updateDayOfWeek() {

        if (!departure.value) {
            return;
        }

        const datePart = departure.value.split("T")[0];
        const parts = datePart.split("-");

        if (parts.length !== 3) {
            return;
        }

        const year = Number(parts[0]);
        const month = Number(parts[1]);
        const day = Number(parts[2]);

        const selectedDate = new Date(year, month - 1, day);

        if (Number.isNaN(selectedDate.getTime())) {
            return;
        }

        dayOfWeek.value = selectedDate.getDay().toString();
    }

    // Validate departure and arrival dates.

    function isValidSchedule() {

        if (!departure.value || !arrival.value) {
            return false;
        }

        return arrival.value > departure.value;
    }

    // Get selected flight values.

    function getFlightValues() {

        return {
            aircraftId: aircraft.value,
            airlineId: airline.value,
            routeId: route.value,
            flightStatus: flightStatus.value,
            departureDateTime: departure.value,
            arrivalDateTime: arrival.value
        };
    }

    /**
     * @typedef {Object} FlightValues
     * @property {string} aircraftId
     * @property {string} airlineId
     * @property {string} routeId
     * @property {string} flightStatus
     * @property {string} departureDateTime
     * @property {string} arrivalDateTime
     */

    /**
     * Check whether the form values are unchanged.
     * @param {FlightValues} values
     * @returns {boolean}
     */
    function flightValuesUnchanged(values) {

        return values.aircraftId === aircraft.value &&
            values.airlineId === airline.value &&
            values.routeId === route.value &&
            values.flightStatus === flightStatus.value &&
            values.departureDateTime === departure.value &&
            values.arrivalDateTime === arrival.value;
    }

    // Reset availability when a relevant field changes.

    aircraft.addEventListener("change", resetAvailability);
    airline.addEventListener("change", resetAvailability);
    route.addEventListener("change", resetAvailability);
    flightStatus.addEventListener("change", resetAvailability);
    arrival.addEventListener("change", resetAvailability);

    departure.addEventListener("change", function () {
        resetAvailability();
        updateDayOfWeek();
    });

    // Check aircraft availability.

    checkButton.addEventListener("click", async function () {

        resetAvailability();

        if (!aircraft.value ||
            !airline.value ||
            !route.value ||
            !departure.value ||
            !arrival.value) {

            showMessage(
                "Please complete all flight information first.",
                "warning"
            );

            return;
        }

        if (!isValidSchedule()) {

            showMessage(
                "Arrival date and time must be after departure date and time.",
                "danger"
            );

            return;
        }

        updateDayOfWeek();

        const selectedValues = getFlightValues();
        const currentRequest = requestNumber;

        checkButton.disabled = true;
        checkButton.textContent = "Checking...";

        try {

            const url = new URL(checkUrl, window.location.origin);

            url.searchParams.set("aircraftId", selectedValues.aircraftId);
            url.searchParams.set("airlineId", selectedValues.airlineId);
            url.searchParams.set("routeId", selectedValues.routeId);
            url.searchParams.set("flightStatus", selectedValues.flightStatus);

            url.searchParams.set(
                "departureDateTime",
                selectedValues.departureDateTime
            );

            url.searchParams.set(
                "arrivalDateTime",
                selectedValues.arrivalDateTime
            );

            const response = await fetch(url.toString(), {
                method: "GET",
                headers: {
                    "Accept": "application/json"
                }
            });

            if (!response.ok) {
                throw new Error("Availability check failed.");
            }

            const data = await response.json();

            if (currentRequest !== requestNumber ||
                !flightValuesUnchanged(selectedValues)) {
                return;
            }

            if (data.available === true) {

                showMessage(
                    data.message || "Aircraft is available for this flight.",
                    "success"
                );

                availabilityConfirmed = true;

            } else {

                showMessage(
                    data.message || "Aircraft is not available for this flight.",
                    "danger"
                );

                availabilityConfirmed = false;
            }

        } catch (error) {

            if (currentRequest !== requestNumber) {
                return;
            }

            availabilityConfirmed = false;

            showMessage(
                "Unable to check availability. Please try again.",
                "danger"
            );

            console.error("Availability error:", error);

        } finally {

            checkButton.disabled = false;

            checkButton.innerHTML =
                '<i class="bi bi-calendar-check me-2"></i> Check Availability';
        }
    });

    // Prevent form submission without a successful availability check.

    form.addEventListener("submit", function (event) {

        if (!isValidSchedule()) {

            event.preventDefault();

            availabilityConfirmed = false;

            showMessage(
                "Arrival date and time must be after departure date and time.",
                "danger"
            );

            return;
        }

        if (!availabilityConfirmed) {

            event.preventDefault();

            showMessage(
                "Please check aircraft availability before saving.",
                "warning"
            );

            result.scrollIntoView({
                behavior: "smooth",
                block: "center"
            });

            return;
        }
    });

    // Initial setup.

    updateDayOfWeek();

});
