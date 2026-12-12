
import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";

function RewardsSection() {
    const { user } = useAuth();

    const [rewards, setRewards] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [redeemingId, setRedeemingId] = useState(null);

    const isParent = user.role === "Parent";

    useEffect(() => {
        const fetchRewards = async () => {
            try {
                const response = await fetch(
                    `http://localhost:5209/api/rewards/user/${user.id}`
                );

                if (!response.ok) {
                    throw new Error();
                }

                const data = await response.json();
                setRewards(data);
            } catch {
                setError("Nie udało się pobrać nagród.");
            } finally {
                setLoading(false);
            }
        };

        fetchRewards();
    }, [user.id]);

    const handleRedeem = async (rewardId) => {
        if (!window.confirm("Czy na pewno chcesz wymienić tę nagrodę?")) {
            return;
        }

        setRedeemingId(rewardId);

        try {
            const response = await fetch(
                "http://localhost:5209/api/RewardRedemptions",
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        rewardId: rewardId,
                        childId: user.id
                    })
                }
            );

            const data = await response.json();

            if (!response.ok) {
                alert(data.message || "Nie udało się wymienić nagrody.");
                return;
            }

            alert("Nagroda została wymieniona!");
            window.location.reload();

        } catch {
            alert("Nie udało się połączyć z serwerem.");
        } finally {
            setRedeemingId(null);
        }
    };

    return (
        <section>
            <h2>Nagrody</h2>

            {loading ? (
                <p>Ładowanie nagród...</p>
            ) : error ? (
                <p>{error}</p>
            ) : rewards.length === 0 ? (
                <p>Brak dostępnych nagród.</p>
            ) : (
                <div>
                    {rewards.map(reward => {
                        const rewardId = reward.id ?? reward.Id;
                        const isActive = reward.isActive ?? reward.IsActive;

                        return (
                            <div key={rewardId}>
                                <h3>{reward.name ?? reward.Name}</h3>

                                <p>
                                    {reward.description ?? reward.Description}
                                </p>

                                <p>
                                    Wymagane punkty: {reward.points ?? reward.Points}
                                </p>

                                <p>
                                    Status: {isActive ? "Aktywna" : "Nieaktywna"}
                                </p>

                                {!isParent && isActive && (
                                    <button
                                        onClick={() => handleRedeem(rewardId)}
                                        disabled={redeemingId === rewardId}
                                    >
                                        {redeemingId === rewardId
                                            ? "Wymienianie..."
                                            : "Wymień"}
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

export default RewardsSection;
