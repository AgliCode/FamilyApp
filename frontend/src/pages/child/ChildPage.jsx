
import { useState, useEffect } from "react";
import { useAuth } from "../../context/AuthContext";
import InvitationsSection from "../../components/InvitationsSection";
import FamilySection from "../../components/FamilySection";
import ChoresSection from "../../components/ChoresSection";
import RewardsSection from "../../components/RewardsSection";
function ChildPage() {
    const { user } = useAuth();
    
    const [familyName, setFamilyName] = useState("");
    const [members, setMembers] = useState([]);
    const [hasFamily, setHasFamily] = useState(false);
    const [loading, setLoading] = useState(true);
    const [familyId, setFamilyId] = useState(null);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    const fetchFamily = async () => {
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
            fetchFamily();
        }, [user.id]);
    
    return (
        <div>
            <h1>Witaj! Strona dziecka</h1>
            <InvitationsSection />

            <FamilySection />
            <ChoresSection />
            <RewardsSection />
        </div>
    );
}

export default ChildPage;
