
import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";

function InvitationsSection() {
    const { user } = useAuth();

    const [invitations, setInvitations] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [processingId, setProcessingId] = useState(null);

    useEffect(() => {
        const fetchInvitations = async () => {
            try {
                const response = await fetch(
                    `http://localhost:5209/api/families/user/${user.id}/invitations`
                );

                if (!response.ok) {
                    throw new Error();
                }

                const data = await response.json();
                setInvitations(data);
            } catch {
                setError("Nie udało się pobrać zaproszeń.");
            } finally {
                setLoading(false);
            }
        };

        fetchInvitations();
    }, [user.id]);

    const handleResponse = async (invitationId, accept) => {
        setError("");
        setProcessingId(invitationId);

        try {
            const response = await fetch(
                `http://localhost:5209/api/families/invitations/${invitationId}/response`,
                {
                    method: "PUT",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        userId: user.id,
                        accept: accept
                    })
                }
            );

            const responseText = await response.text();

            if (!response.ok) {
                throw new Error(
                    responseText || "Nie udało się odpowiedzieć na zaproszenie."
                );
            }

            // Usunięcie obsłużonego zaproszenia z listy.
            setInvitations(previous =>
                previous.filter(invitation =>
                    (invitation.id ?? invitation.Id) !== invitationId
                )
            );

            // Odświeżenie strony, aby zaktualizować również dane rodziny.
            window.location.reload();

        } catch (error) {
            setError(error.message);
        } finally {
            setProcessingId(null);
        }
    };

return (
    <section>
        <h2>Otrzymane zaproszenia</h2>

        {loading ? (
            <p>Ładowanie zaproszeń...</p>
        ) : error && invitations.length === 0 ? (
            <p>{error}</p>
        ) : invitations.length === 0 ? (
            <p>Nie masz żadnych oczekujących zaproszeń.</p>
        ) : (
            <>
                {error && <p style={{ color: "red" }}>{error}</p>}

                {invitations.map(invitation => {
                    const invitationId = invitation.id ?? invitation.Id;

                    return (
                        <div key={invitationId}>
                            <strong>
                                {invitation.familyName ?? invitation.FamilyName}
                            </strong>

                            <p>
                                Zaproszenie od:{" "}
                                {invitation.invitedByFirstName ?? invitation.InvitedByFirstName}
                            </p>

                            <button
                                onClick={() => handleResponse(invitationId, true)}
                                disabled={processingId !== null}
                            >
                                {processingId === invitationId
                                    ? "Przetwarzanie..."
                                    : "Zaakceptuj"}
                            </button>

                            <button
                                onClick={() => handleResponse(invitationId, false)}
                                disabled={processingId !== null}
                            >
                                {processingId === invitationId
                                    ? "Przetwarzanie..."
                                    : "Odrzuć"}
                            </button>
                        </div>
                    );
                })}
            </>
        )}
    </section>
);
}

export default InvitationsSection;
