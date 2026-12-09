function LoginPage(){
    const [login, setLogin] = useState("");
    const [password, setPassword] = useState("");

    return (
        <div>
            <h1>Zaloguj się</h1>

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
                    <label>Hasło:</label>
                    <input
                        type="password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        minLength={6}
                        required
                    />
                </div>

                <button type="submit">Zaloguj się</button>
            </form>
        </div>
    )
}
export default LoginPage;