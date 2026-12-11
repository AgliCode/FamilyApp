
import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";

function ChoresSection() {
    const { user } = useAuth();

    const [chores, setChores] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const fetchChores = async () => {
            try {
                const response = await fetch(
                    `http://localhost:5209/api/chores/user/${user.id}`
                );

                if (!response.ok) {
                    throw new Error();
                }

                const data = await response.json();
                setChores(data);
            } catch {
                setError("Nie udało się pobrać obowiązków.");
            } finally {
                setLoading(false);
            }
        };

        fetchChores();
    }, [user.id]);

    const isParent = user.role === "Parent";

    return (
        <section>
            <h2>Obowiązki</h2>

            {loading ? (
                <p>Ładowanie obowiązków...</p>
            ) : error ? (
                <p>{error}</p>
            ) : chores.length === 0 ? (
                <p>Brak obowiązków.</p>
            ) : (
                <div>
                    {chores.map(chore => {
                        const choreId = chore.id ?? chore.Id;
                        const assignedToUserId =
                            chore.assignedToUserId ?? chore.AssignedToUserId;
                        const assignedChild = chore.assignedToUserId != null
                            ? chore.assignedToUserId
                            : chore.AssignedToUserId;

                        return (
                            <div
                                key={choreId}
                                style={{
                                    border: "1px solid #ccc",
                                    borderRadius: "8px",
                                    padding: "15px",
                                    marginBottom: "10px"
                                }}
                            >
                                <h3>{chore.name ?? chore.Name}</h3>

                                <p>
                                    {chore.description ?? chore.Description}
                                </p>

                                <p>
                                    Punkty: {chore.points ?? chore.Points}
                                </p>

                                <p>
                                    Częstotliwość: {chore.frequency ?? chore.Frequency}
                                </p>

                                <p>
                                    Przypisanie:{" "}
                                    {assignedChild == null
                                        ? "Dostępne dla wszystkich"
                                        : `${
                                            chore.AssignedToFirstName
                                        }`}
                                </p>

                                {isParent && (
                                    <p>
                                        Status:{" "}
                                        {(chore.isActive ?? chore.IsActive)
                                            ? "Aktywne"
                                            : "Nieaktywne"}
                                    </p>
                                )}
                            </div>
                        );
                    })}
                </div>
            )}
        </section>
    );
}

export default ChoresSection;
