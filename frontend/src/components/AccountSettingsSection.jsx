
import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

function AccountSettingsSection() {
    const { user, logout } = useAuth();
    const navigate = useNavigate();

    const [family, setFamily] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        fetch(`http://localhost:5209/api/families/user/${user.id}`)
            .then(response => response.json())
            .then(data => {
                if (data.hasFamily) {
                    setFamily(data.family);
                }
            })
            .catch(error => console.error("Błąd pobierania rodziny:", error))
            .finally(() => setLoading(false));
    }, [user.id]);

    const isFamilyCreator =
        user.role === "Parent" &&
        family?.createdByUserId === user.id;

    const handleDeleteAccount = async () => {
        let message = "Czy na pewno chcesz usunąć swoje konto? Tej operacji nie można cofnąć.";

        if (user.role === "Child") {
            message += "\n\nTwoje punkty, historia wykonanych obowiązków i wymienionych nagród zostaną usunięte. Przypisane do Ciebie obowiązki staną się ponownie dostępne.";
        } else if (isFamilyCreator) {
            message += "\n\nPonieważ jesteś założycielem rodziny, usunięte zostaną również dane rodziny, obowiązki, nagrody i historia jej członków.";
        } else {
            message += "\n\nTwoje konto zostanie usunięte, ale dane rodziny, dzieci i ich historia pozostaną.";
        }

        if (!window.confirm(message)) {
            return;
        }

        try {
            const response = await fetch(
                `http://localhost:5209/api/users/${user.id}`,
                { method: "DELETE" }
            );

            if (!response.ok) {
                alert("Nie udało się usunąć konta.");
                return;
            }

            logout();
            navigate("/");
        } catch (error) {
            console.error("Błąd usuwania konta:", error);
            alert("Wystąpił błąd podczas usuwania konta.");
        }
    };

    if (loading) {
        return <p>Ładowanie ustawień...</p>;
    }

    return (
        <section>
            <h2>Ustawienia konta</h2>

            <p>
                Tutaj możesz zarządzać swoim kontem.
            </p>

            <button onClick={handleDeleteAccount}>
                Usuń konto
            </button>
        </section>
    );
}

export default AccountSettingsSection;
