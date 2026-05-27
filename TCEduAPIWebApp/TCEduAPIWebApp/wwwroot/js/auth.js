async function login(event) {
    event.preventDefault();

    const email = document.getElementById('email').value.trim();
    const password = document.getElementById('password').value.trim();
    const errorMsg = document.getElementById('error-msg');
    errorMsg.innerText = "";

    try
    {
        const response = await fetch('/login', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ email: email, password: password })
        });

        if (response.ok)
        {
            const data = await response.json();
            localStorage.setItem('accessToken', data.accessToken);
            window.location.href = '/Index.html';
        }
        else
        {
            const errorData = await response.json();
            console.error("Server error details:", errorData);
            errorMsg.innerText = "Invalid email or password";
        }
    } catch (error)
    {
        console.error('Error:', error);
        errorMsg.innerText = "Connection error";
    }
}

async function register(event) {
    event.preventDefault();

    const email = document.getElementById('email').value.trim();
    const password = document.getElementById('password').value.trim();
    const errorMsg = document.getElementById('error-msg');
    errorMsg.innerText = "";

    try
    {
        const response = await fetch('/register', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ email: email, password: password })
        });

        if (response.ok)
        {
            alert("Registration successful");
            window.location.href = '/login.html';
        }
        else
        {
            const errorData = await response.json();
            console.error("Server error details:", errorData);

            let errorMessage = "Registration failed";
            if (errorData.errors)
            {
                errorMessage = Object.values(errorData.errors).flat().join(' ');
            }
            errorMsg.innerText = errorMessage;
        }
    } catch (error) {
        console.error('Fetch error:', error);
        errorMsg.innerText = "Connection error";
    }
}
function logout() {
    localStorage.removeItem('accessToken');
    window.location.href = '/login.html';
}