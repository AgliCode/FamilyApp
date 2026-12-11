
import { useAuth } from "../context/AuthContext";
import { useState, useEffect } from "react";

function FamilySection({ onInviteClick }) {
    const { user } = useAuth();
    const [familyName, setFamilyName] = useState("");
    const [members, setMembers] = useState([]);
    const [hasFamily, setHasFamily] = useState(false);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    const isParent = user.role === "Parent";

    useEffect(() => {
        const fetchFamily = async () => {
            try {
                const response = await fetch(
                    `http://localhost:5209/api/families/user/${user.id}`
                );

                if (!response.ok) {
                    throw new Error();
                }

                const data = await response.json();

                setHasFamily(data.hasFamily);

                if (data.hasFamily) {
                    setFamilyName(data.family.name);
                    setMembers(data.members);
                }
            } catch {
                setError("Nie udało się pobrać danych rodziny.");
            } finally {
                setLoading(false);
            }
        };

        fetchFamily();
    }, [user.id]);


    return (
        <section>
            <h2>Twoja rodzina</h2>

            {loading ? (
                <p>Ładowanie danych rodziny...</p>
            ) : hasFamily ? (
                <div>
                    <h3>{familyName}</h3>

                    <h4>Członkowie:</h4>

                    <ul>
                        {members.map((member) => (
                            <li key={member.Id ?? member.id}>
                                {member.FirstName ?? member.firstName} 
                                ({member.Role ?? member.role})
                            </li>
                        ))}
                    </ul>

                    {isParent && (
                        <button onClick={onInviteClick}>
                            Dodaj członków rodziny
                        </button>
                    )}
                </div>
            ) : (
                <p>Nie należysz jeszcze do żadnej rodziny.</p>
            )}
        </section>
    );
}

export default FamilySection;
