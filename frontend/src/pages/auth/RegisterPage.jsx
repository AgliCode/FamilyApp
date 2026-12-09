
import { useState } from "react";

function RegisterPage() {
    const [login, setLogin] = useState("");
    const [firstName, setFirstName] = useState("");
    const [password, setPassword] = useState("");
    const [role, setRole] = useState("Child");

    const handleSubmit = async (e) => {
        e.preventDefault();
        setMessage("");

        try {
            const response = await fetch("http://localhost:5209/api/users", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    login,
                    firstName,
                    password,
                    role
                })
            });

            const data = await response.json();

            if (!response.ok) {
                
                return;
            }

            setMessage("Użytkownik został dodany!");

            setLogin("");
            setFirstName("");
            setPassword("");
            setRole("Child");
        } catch {
            
        }
    };

    return (
        <div>
            <h1>Dodaj użytkownika</h1>

            <form onSubmit={handleSubmit}>
                <div>
                    <label>Login:</label>
                    <input
                        type="text"
                        value={login}
                        onChange={(e) => setLogin(e.target.value)}
                        required
                    />
                </div>

                <div>
                    <label>Imię:</label>
                    <input
                        type="text"
                        value={firstName}
                        onChange={(e) => setFirstName(e.target.value)}
                        required
                    />
                </div>

                <div>
                    <label>Hasło:</label>
                    <input
                        type="password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        minLength={6}
                        required
                    />
                </div>

                <div>
                    <label>Rola:</label>
                    <select
                        value={role}
                        onChange={(e) => setRole(e.target.value)}
                    >
                        <option value="Parent">Rodzic</option>
                        <option value="Child">Dziecko</option>
                    </select>
                </div>

                <button type="submit">Dodaj użytkownika</button>
            </form>
        </div>
    );
}

export default RegisterPage;
