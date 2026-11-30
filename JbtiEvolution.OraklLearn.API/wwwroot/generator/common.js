// ----------------------------------------------
// A red border and a shadow are added to the input field.
// The border disappears after being checked.
// ----------------------------------------------
function markMissingCheckes(inputs, message) {

    function resetErrorBorder() {

        inputs.forEach(input => {
            input.style.border = null;
            input.style.boxShadow = null;
            input.removeEventListener("click", resetErrorBorder);

            if (message != null)
                document.getElementById(`${input.id}-error`).style.display = 'none';
        });
    }

    markInputInvalid(inputs, message);
    inputs.forEach(input => input.addEventListener("click", resetErrorBorder));
}


// ----------------------------------------------
// A red border and a shadow are added to the input field.
// ----------------------------------------------
function markInputInvalid(inputs, message) {

    inputs.forEach(input => {

        input.style.border = '2px solid #c46c00';
        input.style.boxShadow = '0px 0px 4px #c46c00';

        if (message != null) {
            let error = document.getElementById(`${input.id}-error`);

            error.innerText = message;
            error.style.display = 'block';
        }
    });
}


// ----------------------------------------------
// Remove the red border and shadow from the input field.
// ----------------------------------------------
function markInputValid(inputs) {

    inputs.forEach(input => {

        input.style.border = '';
        input.style.boxShadow = '';

        const error = document.getElementById(`${input.id}-error`);

        if (error)
            error.style.display = 'none';
    });
}