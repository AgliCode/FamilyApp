
import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";

function ChoresSection() {
    const { user } = useAuth();

    const [chores, setChores] = useState([]);
    const [points, setPoints] = useState(0);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [completingId, setCompletingId] = useState(null);

    const isParent = user.role === "Parent";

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

    const fetchPoints = async () => {
        try {
            const response = await fetch(
                `http://localhost:5209/api/points/user/${user.id}`
            );

            if (!response.ok) {
                throw new Error();
            }

            const data = await response.json();
            setPoints(data.currentPoints ?? data.CurrentPoints ?? 0);
        } catch {
            console.error("Nie udało się pobrać punktów.");
        }
    };

    useEffect(() => {
        fetchChores();

        if (!isParent) {
            fetchPoints();
        }
    }, [user.id]);

    const handleComplete = async (choreId) => {
        setCompletingId(choreId);

        try {
            const response = await fetch(
                `http://localhost:5209/api/chores/${choreId}/complete`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        childId: user.id
                    })
                }
            );

            const data = await response.json();

            if (!response.ok) {
                setError(data.message || "Nie udało się zrealizować obowiązku.");
                return;
            }

            setPoints(data.currentPoints ?? data.CurrentPoints ?? 0);

            await fetchChores();
        } catch {
            setError("Nie udało się połączyć z serwerem.");
        } finally {
            setCompletingId(null);
        }
    };

    return (
        <section>
            <h2>Obowiązki</h2>

            {!isParent && (
                <p>
                    Twoje punkty: <strong>{points}</strong>
                </p>
            )}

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

                        const assignedChild =
                            chore.assignedToFirstName ??
                            chore.AssignedToFirstName;

                        const isActive = chore.isActive ?? chore.IsActive;

                        return (
                            <div key={choreId}>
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
                                    {assignedToUserId == null
                                        ? "Dostępne dla wszystkich"
                                        : `Przypisane do: ${assignedChild}`}
                                </p>

                                {isParent && (
                                    <p>
                                        Status: {isActive ? "Aktywne" : "Nieaktywne"}
                                    </p>
                                )}

                                {!isParent &&
                                    assignedToUserId === user.id && (
                                        <button
                                            onClick={() => handleComplete(choreId)}
                                            disabled={completingId === choreId}
                                        >
                                            {completingId === choreId
                                                ? "Realizowanie..."
                                                : "Zrealizuj"}
                                        </button>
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
