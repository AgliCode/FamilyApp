
import { useAuth } from "../context/AuthContext";

function FamilySection({
    familyName,
    members,
    hasFamily,
    loading,
    onInviteClick
}) {
    const { user } = useAuth();
    const isParent = user.role === "Parent";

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
