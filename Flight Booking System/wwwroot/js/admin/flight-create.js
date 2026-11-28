
"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const aircraft = document.getElementById("AircraftId");
    const airline = document.getElementById("AirlineId");
    const route = document.getElementById("RouteId");
    const flightStatus = document.getElementById("FlightStatus");

    const departure = document.getElementById("DepartureDateTime");
    const arrival = document.getElementById("ArrivalDateTime");
    const dayOfWeek = document.getElementById("DayOfWeek");

    const result = document.getElementById("availabilityResult");
    const form = document.getElementById("createFlightForm");

    if (!(aircraft instanceof HTMLSelectElement) ||
        !(airline instanceof HTMLSelectElement) ||
        !(route instanceof HTMLSelectElement) ||
        !(flightStatus instanceof HTMLSelectElement) ||
        !(departure instanceof HTMLInputElement) ||
        !(arrival instanceof HTMLInputElement) ||
        !(dayOfWeek instanceof HTMLSelectElement) ||
        !(result instanceof HTMLDivElement) ||
        !(form instanceof HTMLFormElement)) {

        console.error("Create Flight elements are missing or have an unexpected type.");
        return;
    }

    const availableUrl = form.dataset.availableUrl;

    if (!availableUrl) {
        console.error("Available aircraft URL is missing.");
        return;
    }

    let requestNumber = 0;
    let currentController = null;

    // Display messages.

    function showMessage(message, type = "info") {

        result.className = "alert alert-" + type + " mt-3";
        result.textContent = message;
        result.style.display = "block";
    }

    function hideMessage() {

        result.style.display = "none";
        result.textContent = "";
    }

    // Clear aircraft options.

    function clearAircrafts(message = "Select route, airline and flight times first") {

        aircraft.innerHTML = "";

        const option = document.createElement("option");
        option.value = "";
        option.textContent = message;

        aircraft.appendChild(option);
        aircraft.value = "";
        aircraft.disabled = true;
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

    // Validate flight times.

    function isValidSchedule() {

        if (!departure.value || !arrival.value) {
            return false;
        }

        return arrival.value > departure.value;
    }

    // Check whether enough information is available.

    function hasRequiredValues() {

        return airline.value !== "" &&
            route.value !== "" &&
            departure.value !== "" &&
            arrival.value !== "";
    }

    // Load available aircraft automatically.

    async function loadAvailableAircrafts() {

        requestNumber++;

        const currentRequest = requestNumber;

        if (currentController) {
            currentController.abort();
            currentController = null;
        }

        clearAircrafts();
        hideMessage();

        if (!hasRequiredValues()) {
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

        aircraft.disabled = true;

        const loadingOption = document.createElement("option");
        loadingOption.value = "";
        loadingOption.textContent = "Loading available aircraft...";
        aircraft.innerHTML = "";
        aircraft.appendChild(loadingOption);

        const controller = new AbortController();
        currentController = controller;

        try {

            const url = new URL(availableUrl, window.location.origin);

            url.searchParams.set("airlineId", airline.value);
            url.searchParams.set("routeId", route.value);
            url.searchParams.set("departureDateTime", departure.value);
            url.searchParams.set("arrivalDateTime", arrival.value);
            url.searchParams.set("flightStatus", flightStatus.value);

            const response = await fetch(url.toString(), {
                method: "GET",
                headers: {
                    "Accept": "application/json"
                },
                signal: controller.signal
            });

            if (!response.ok) {
                throw new Error("Unable to load available aircraft.");
            }

            const data = await response.json();

            if (currentRequest !== requestNumber) {
                return;
            }

            aircraft.innerHTML = "";

            const placeholder = document.createElement("option");
            placeholder.value = "";
            placeholder.textContent = "Select an available aircraft";

            aircraft.appendChild(placeholder);

            if (!data.success) {

                aircraft.disabled = true;

                showMessage(
                    data.message || "Unable to check aircraft availability.",
                    "danger"
                );

                return;
            }

            if (!Array.isArray(data.aircrafts) ||
                data.aircrafts.length === 0) {

                aircraft.disabled = true;

                showMessage(
                    data.message || "No aircraft available for this route and time.",
                    "warning"
                );

                return;
            }

            data.aircrafts.forEach(function (item) {

                if (item.id === undefined ||
                    item.displayName === undefined) {
                    return;
                }

                const option = document.createElement("option");

                option.value = String(item.id);
                option.textContent = item.displayName;

                aircraft.appendChild(option);
            });

            if (aircraft.options.length <= 1) {

                aircraft.disabled = true;

                showMessage(
                    "No valid aircraft were returned.",
                    "warning"
                );

                return;
            }

            aircraft.disabled = false;

            showMessage(
                data.message || "Available aircraft loaded successfully.",
                "success"
            );

        } catch (error) {

            if (error.name === "AbortError") {
                return;
            }

            if (currentRequest !== requestNumber) {
                return;
            }

            clearAircrafts("Unable to load aircraft");

            showMessage(
                "Unable to load available aircraft. Please try again.",
                "danger"
            );

            console.error("Aircraft availability error:", error);

        } finally {

            if (currentRequest === requestNumber) {
                currentController = null;
            }
        }
    }

    // Reload aircraft when route, airline or schedule changes.

    route.addEventListener("change", loadAvailableAircrafts);
    airline.addEventListener("change", loadAvailableAircrafts);

    departure.addEventListener("change", function () {
        updateDayOfWeek();
        loadAvailableAircrafts();
    });

    arrival.addEventListener("change", loadAvailableAircrafts);

    flightStatus.addEventListener("change", loadAvailableAircrafts);

    // Initial aircraft state.

    clearAircrafts();

    updateDayOfWeek();

    // Final client-side validation before submitting.

    form.addEventListener("submit", function (event) {

        if (!isValidSchedule()) {

            event.preventDefault();

            showMessage(
                "Arrival date and time must be after departure date and time.",
                "danger"
            );

            return;
        }

        if (!aircraft.value || aircraft.disabled) {

            event.preventDefault();

            showMessage(
                "Please select an available aircraft before saving.",
                "warning"
            );

            aircraft.scrollIntoView({
                behavior: "smooth",
                block: "center"
            });
        }
    });

});
