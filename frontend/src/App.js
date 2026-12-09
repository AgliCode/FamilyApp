
import { useState } from "react";
import { BrowserRouter, Routes, Route, Link } from "react-router-dom";

import LoginPage from "./pages/auth/LoginPage"
import RegisterPage from "./pages/auth/RegisterPage";
import ParentPage from "./pages/parent/ParentPage";
import ChildPage from "./pages/child/ChildPage";


function App() {
    return (
        <BrowserRouter>
            <nav>
                <Link to="/login">Logowanie</Link>{" | "}
                <Link to="/register">Rejestracja</Link>{" | "}
                <Link to="/parent">Rodzic</Link>{" | "}
                <Link to="/child">Dziecko</Link>
            </nav>

            <Routes>
                <Route path="/login" element={<LoginPage />} />
                <Route path="/register" element={<RegisterPage />} />
                <Route path="/parent" element={<ParentPage />} />
                <Route path="/child" element={<ChildPage />} />
            </Routes>
        </BrowserRouter>
    );
}

export default App;
