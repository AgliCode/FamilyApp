
import { useState } from "react";
import { useAuth } from "../../context/AuthContext";

function ChoreFormPopup({ members, onClose, onCreated }) {
    const { user } = useAuth();
    const [name, setName] = useState("");
    const [description, setDescription] = useState("");
    const [points, setPoints] = useState(10);
    const [assignedToUserId, setAssignedToUserId] = useState("");
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);

    const children = members.filter(member =>
        (member.role ?? member.Role) === "Child"
    );

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError("");
        setSaving(true);

        try {
            const response = await fetch("http://localhost:5209/api/chores", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    name,
                    description,
                    points: Number(points),
                    assignedToUserId: assignedToUserId
                        ? Number(assignedToUserId)
                        : null,
                    createdByUserId: user.id
                })
            });

            const responseText = await response.text();

            let data;
            try {
                data = JSON.parse(responseText);
            } catch {
                data = responseText;
            }

            if (!response.ok) {
                setError(
                    typeof data === "string"
                        ? data
                        : data.message || "Nie udało się dodać obowiązku."
                );
                return;
            }

            onCreated();
            onClose();
        } catch {
            setError("Nie udało się połączyć z serwerem.");
        } finally {
            setSaving(false);
        }
        window.location.reload()
    };

    return (
        <div style={{
            position: "fixed",
            inset: 0,
            backgroundColor: "rgba(0, 0, 0, 0.5)",
            display: "flex",
            justifyContent: "center",
            alignItems: "center",
            zIndex: 1000
        }}>
            <div style={{
                backgroundColor: "white",
                color: "black",
                padding: "25px",
                borderRadius: "10px",
                width: "450px",
                maxWidth: "90%",
                maxHeight: "85vh",
                overflowY: "auto"
            }}>
                <h2>Dodaj nowy obowiązek</h2>

                <form onSubmit={handleSubmit}>
                    <div style={{ marginBottom: "15px" }}>
                        <label>Nazwa obowiązku:</label>
                        <input
                            type="text"
                            value={name}
                            onChange={e => setName(e.target.value)}
                            required
                            maxLength={100}
                            style={{ width: "100%" }}
                        />
                    </div>

                    <div style={{ marginBottom: "15px" }}>
                        <label>Opis:</label>
                        <textarea
                            value={description}
                            onChange={e => setDescription(e.target.value)}
                            rows={3}
                            style={{ width: "100%" }}
                        />
                    </div>

                    <div style={{ marginBottom: "15px" }}>
                        <label>Liczba punktów:</label>
                        <input
                            type="number"
                            value={points}
                            onChange={e => setPoints(e.target.value)}
                            min="0"
                            required
                            style={{ width: "100%" }}
                        />
                    </div>

                    <div style={{ marginBottom: "15px" }}>
                        <label>Przypisz do:</label>
                        <select
                            value={assignedToUserId}
                            onChange={e => setAssignedToUserId(e.target.value)}
                            style={{ width: "100%" }}
                        >
                            <option value="">Dostępne dla wszystkich</option>

                            {children.map(child => (
                                <option
                                    key={child.Id ?? child.Id}
                                    value={child.Id ?? child.Id}
                                >
                                    {child.FirstName}
                                </option>
                            ))}
                        </select>
                    </div>

                    {error && (
                        <p style={{ color: "red" }}>{error}</p>
                    )}

                    <div style={{
                        display: "flex",
                        justifyContent: "flex-end",
                        gap: "10px",
                        marginTop: "20px"
                    }}>
                        <button
                            type="button"
                            onClick={onClose}
                            disabled={saving}
                        >
                            Anuluj
                        </button>

                        <button type="submit" disabled={saving}>
                            {saving ? "Zapisywanie..." : "Dodaj obowiązek"}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
}

export default ChoreFormPopup;
