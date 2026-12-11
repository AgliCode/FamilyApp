
import { useState } from "react";
import { useAuth } from "../../context/AuthContext";
import { useNavigate } from "react-router-dom";

function Login() {
    const navigate = useNavigate();
    const { user, login, logout } = useAuth();

    const [loginValue, setLoginValue] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");

    const handleLogin = async (e) => {
        e.preventDefault();
        setError("");

        try {
            const response = await fetch("http://localhost:5209/api/auth/login", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    login: loginValue,
                    password: password
                })
            });

            if (!response.ok) {
                setError("Nieprawidłowy login lub hasło.");
                return;
            }

            const userData = await response.json();
            login(userData);

            setPassword("");

            if (userData.role === "Parent") {
                navigate("/parent");
            } else if (userData.role === "Child") {
                navigate("/child");
            }
            
        } catch (error) {
            setError("Nie udało się połączyć z serwerem.");
        }
    };

    

    return (
        <div>
            <h2>Logowanie</h2>

            <form onSubmit={handleLogin}>
                <div>
                    <label>Login:</label>
                    <input
                        type="text"
                        value={loginValue}
                        onChange={(e) => setLoginValue(e.target.value)}
                        required
                    />
                </div>

                <div>
                    <label>Hasło:</label>
                    <input
                        type="password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        required
                    />
                </div>

                <button type="submit">Zaloguj</button>
            </form>

            {error && <p>{error}</p>}
        </div>
    );
}

export default Login;
