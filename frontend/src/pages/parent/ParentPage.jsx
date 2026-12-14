
import { useState, useEffect } from "react";
import { useAuth } from "../../context/AuthContext";
import InvitationsSection from "../../components/InvitationsSection";
import FamilySection from "../../components/FamilySection";
import ChoreFormPopup from "../../components/Parent/ChoreFormPopup";
import ChoresSection from "../../components/ChoresSection";
import RewardsSection from "../../components/RewardsSection";
import RewardFormPopup from "../../components/Parent/RewardFormPopup";
import AccountSettingsSection from "../../components/AccountSettingsSection";

function ParentPage() {
    const { user } = useAuth();

    const [showChorePopup, setShowChorePopup] = useState(false);
    const [showRewardPopup, setShowRewardPopup] = useState(false);

    const [familyName, setFamilyName] = useState("");
    const [members, setMembers] = useState([]);
    const [hasFamily, setHasFamily] = useState(false);
    const [loading, setLoading] = useState(true);

    const [newFamilyName, setNewFamilyName] = useState("");
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    const [showInvitePopup, setShowInvitePopup] = useState(false);
    const [availableUsers, setAvailableUsers] = useState([]);
    const [invitationError, setInvitationError] = useState("");

    const [familyId, setFamilyId] = useState(null);

    const fetchFamily = async () => {
        if (!user) return;
        try {
            setLoading(true);

            const response = await fetch(
                `http://localhost:5209/api/families/user/${user.id}`
            );

            if (!response.ok) {
                throw new Error("Nie udało się pobrać danych rodziny.");
            }

            const data = await response.json();

            setHasFamily(data.hasFamily);

            if (data.hasFamily) {
                setFamilyId(data.family.id);
                setFamilyName(data.family.name);
                setMembers(data.members);
            } else {
                setFamilyId(null);
                setFamilyName("");
                setMembers([]);
            }
        } catch {
            setError("Nie udało się pobrać danych rodziny.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        if (user) {
            fetchFamily();
        }
    }, [user?.id]);

    const handleCreateFamily = async (e) => {
        e.preventDefault();

        setMessage("");
        setError("");

        try {
            const response = await fetch("http://localhost:5209/api/families", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    name: newFamilyName,
                    createdByUserId: user.id
                })
            });

            const data = await response.json();

            if (!response.ok) {
                setError(
                    typeof data === "string"
                        ? data
                        : "Nie udało się utworzyć rodziny."
                );
                return;
            }

            setMessage("Rodzina została utworzona!");
            setNewFamilyName("");

            await fetchFamily();
        } catch {
            setError("Nie udało się połączyć z serwerem.");
        }
    };

    const fetchAvailableUsers = async () => {
        setInvitationError("");

        try {
            const response = await fetch(
                `http://localhost:5209/api/families/${familyId}/available-users/${user.id}`
            );

            if (!response.ok) {
                throw new Error();
            }

            const data = await response.json();
            setAvailableUsers(data);
        } catch {
            setInvitationError("Nie udało się pobrać listy użytkowników.");
        }
    };

    const openInvitePopup = async () => {
        setAvailableUsers([]);
        setShowInvitePopup(true);
        await fetchAvailableUsers();
    };

    
    const handleInvite = async (invitedUserId) => {
        setInvitationError("");

        try {
            const response = await fetch(
                `http://localhost:5209/api/families/${familyId}/invitations`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        invitedUserId: invitedUserId,
                        invitedByUserId: user.id
                    })
                }
            );

            const responseText = await response.text();

            let data;

            try {
                data = JSON.parse(responseText);
            } catch {
                data = responseText;
            }

            console.log("Odpowiedź serwera:", response.status, data);

            if (!response.ok) {
                setInvitationError(
                    typeof data === "string"
                        ? data
                        : data.message || "Nie udało się wysłać zaproszenia."
                );
                return;
            }

            setAvailableUsers(previousUsers =>
                previousUsers.filter(
                    availableUser =>
                        (availableUser.id ?? availableUser.Id) !== invitedUserId
                )
            );

        } catch (error) {
            console.error("Błąd wysyłania zaproszenia:", error);
            setInvitationError("Nie udało się połączyć z serwerem.");
        }
    };

    if (!user) {
        return null;
    }
    return (
        <div>
            <h1>Witaj! Strona rodzica</h1>
            <AccountSettingsSection/>

            <FamilySection onInviteClick={openInvitePopup} />

            {hasFamily && (
                <section>                    
                    <ChoresSection />

                    <button onClick={() => setShowChorePopup(true)}>
                        Dodaj nowy obowiązek
                    </button>

                    <RewardsSection/>
                    <button onClick={() => setShowRewardPopup(true)}>
                        Dodaj nową nagrodę
                    </button>

                    {showRewardPopup && (
                    <RewardFormPopup
                        onClose={() => setShowRewardPopup(false)}
                        onCreated={() => window.location.reload()}
                    />
                    )}
                </section>
            )}

            {showChorePopup && (
                <ChoreFormPopup
                    members={members}
                    onClose={() => setShowChorePopup(false)}
                    onCreated={() => {
                        console.log("Dodano nowy obowiązek.");
                    }}
                />
            )}

            
            {showInvitePopup && (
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
                        padding: "25px",
                        borderRadius: "10px",
                        width: "450px",
                        maxWidth: "90%",
                        maxHeight: "80vh",
                        display: "flex",
                        flexDirection: "column"
                    }}>
                        <h2>Dodaj członków rodziny</h2>

                        <p>Wybierz użytkowników, których chcesz zaprosić.</p>

                        {invitationError && (
                            <p style={{ color: "red" }}>{invitationError}</p>
                        )}

                        <div style={{
                            overflowY: "auto",
                            flex: 1,
                            minHeight: "100px"
                        }}>
                            {availableUsers.length === 0 ? (
                                <p>Brak dostępnych użytkowników.</p>
                            ) : (
                                availableUsers.map(availableUser => (
                                    <div
                                        key={availableUser.Id}
                                        style={{
                                            display: "flex",
                                            justifyContent: "space-between",
                                            alignItems: "center",
                                            padding: "10px",
                                            borderBottom: "1px solid #ddd",
                                            gap: "10px",
                                            color: "black"
                                        }}
                                    >
                                        <div>
                                            <strong>{availableUser.FirstName}</strong>
                                            <p>{availableUser.Login}</p>
                                        </div>

                                        <button onClick={() => handleInvite(availableUser.Id)}>
                                            Zaproś
                                        </button>
                                    </div>
                                ))
                            )}
                        </div>

                        <button
                            onClick={() => setShowInvitePopup(false)}
                            style={{ marginTop: "15px" }}
                        >
                            Zamknij
                        </button>
                    </div>
                </div>
            )}

            <hr />

            {!hasFamily && !loading && (
                <div>
                    <h2>Utwórz rodzinę</h2>

                    <form onSubmit={handleCreateFamily}>
                        <div>
                            <label>Nazwa rodziny:</label>
                            <input
                                type="text"
                                value={newFamilyName}
                                onChange={(e) => setNewFamilyName(e.target.value)}
                                required
                            />
                        </div>

                        <button type="submit">Utwórz rodzinę</button>
                    </form>

             
                </div>
            )}

            {message && <p>{message}</p>}
            {error && <p>{error}</p>}
            <InvitationsSection />
            
            
        </div>
    );
}

export default ParentPage;
