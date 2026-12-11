import { API_ENDPOINTS } from "../../../Configration/Urls";
import { useEffect, useState } from "react";
import CreateBudgetPopup from "./CreateBudgetPopup";
import EditBudgetPopup from "./EditBudgetPopup";
import DeleteBudgetPopup from "./DeleteBudgetPopup";
import "/src/Css/Dashboard/BudgetPage/Budgets.css";

export default function Budgets() {
  const [Budgets, setBudgets] = useState([]);
  const [categories, setCategories] = useState([]);
  const [subCategories, setSubCategories] = useState([]);
  const [isCreateBudgetOpen, setIsCreateBudgetOpen] = useState(false);
  const [isEditBudgetOpen, setIsEditBudgetOpen] = useState(false);
  const [isDeleteBudgetOpen, setIsDeleteBudgetOpen] = useState(false);
  const [selectedCategory, setSelectedCategory] = useState(null);
  const [selectedBudget, setSelectedBudget] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchAllCategories = async () => {
    const token = localStorage.getItem("token");
    if (!token) return;

    try {
      const response = await fetch(API_ENDPOINTS.getAllExpenseCategories, {
        headers: { Authorization: "Bearer " + token },
      });

      if (!response.ok) {
        throw new Error("Failed to fetch expense categories");
      }

      const data = await response.json();

      const sortedExpenseSubCategories = data
        .flatMap((category) => category.subCategory || [])
        .sort((a, b) => new Date(a.createdAt) - new Date(b.createdAt));

      setSubCategories(sortedExpenseSubCategories);
      setCategories(data);
    } catch (error) {
      setError(`Error fetching all expense categories: ${error.message}`);
    }
  };

  const fetchAllBudgets = async () => {
    const token = localStorage.getItem("token");
    if (!token) {
      setError("User must be logged in");
      return;
    }

    setError("");

    try {
      const response = await fetch(API_ENDPOINTS.getAllBudgets, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all budgets");
        throw new Error("Failed to fetch all budgets");
      }

      const data = await response.json();

      const sortedBudgets = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt)
      );
      setBudgets(sortedBudgets);
    } catch (error) {
      setError(`Error fetching all budgets: ${error.message}`);
    }
  };

  const loadPageData = async () => {
    setLoading(true);
    setError(null);
    await Promise.all([fetchAllBudgets(), fetchAllCategories()]);
    setLoading(false);
  };

  useEffect(() => {
    loadPageData();
  }, []);

  const handleCreateBudgetPopup = (category) => {
    setSelectedCategory(category);
    setIsCreateBudgetOpen(true);
  };

  const handleEditBudgetPopup = (budget, category) => {
    setSelectedCategory(category);
    setSelectedBudget(budget);
    setIsEditBudgetOpen(true);
  };

  const handleDeleteBudgetPopup = (budget) => {
    setSelectedBudget(budget);
    setIsDeleteBudgetOpen(true);
  };

  return (
    <div>
      <h2 className="budgets-title">Budgets:</h2>

      {error && <div className="create-acc-error">{error}</div>}

      <div className="viewAcc-transactions">
        {loading ? (
          <p className="notMade">Loading...</p>
        ) : categories.length === 0 ? (
          <p className="notMade">No Categories yet</p>
        ) : (
          categories.map((category) => {
            const categoryBudgets = (category.budgets || []).filter((b) => !b.subCategoryId);
            const categorySubCategories = subCategories.filter(
              (sc) => sc.categoryId === category.id
            );

            return (
              <div className="categories-map" key={category.id}>
                <input
                  type="text"
                  value={`${category.name} ${category.icon}`}
                  readOnly
                />

                {categoryBudgets.length === 0 ? (
                  <div className="categories-budgets">
                    <p className="no-budgets">No budgets yet</p>
                  </div>
                ) : (
                  categoryBudgets.map((budget) => (
                    <div key={budget.id}>
                      <p>
                        2026 {budget.month} {budget.monthlyLimit}$
                      </p>

                      <button
                        type="button"
                        className="edit-budget"
                        onClick={() => handleEditBudgetPopup(budget, category)}
                      >
                        Edit budget
                      </button>

                      <button
                        type="button"
                        className="delete-budget"
                        onClick={() => handleDeleteBudgetPopup(budget)}
                      >
                        Delete budget
                      </button>
                    </div>
                  ))
                )}

                {categorySubCategories.length > 0 && (
                  <div className="subCategories-budget">
                    {categorySubCategories.map((subCategory) => {
                      const subBudgets = subCategory.budgets || [];

                      return (
                        <div className="subCategories-map" key={subCategory.id}>
                          <input
                            type="text"
                            value={`${subCategory.name} ${subCategory.icon}`}
                            readOnly
                          />

                          {subBudgets.length === 0 ? (
                            <div className="subCategories-budgets">
                              <p className="no-budgets">No budgets yet</p>
                            </div>
                          ) : (
                            subBudgets.map((subBudget) => (
                              <div key={subBudget.id}>
                                <p>
                                  2026 {subBudget.month} {subBudget.monthlyLimit}$
                                </p>

                                <button
                                  type="button"
                                  className="edit-budget"
                                  onClick={() =>
                                    handleEditBudgetPopup(subBudget, category)
                                  }
                                >
                                  Edit budget
                                </button>

                                <button
                                  type="button"
                                  className="delete-budget"
                                  onClick={() =>
                                    handleDeleteBudgetPopup(subBudget)
                                  }
                                >
                                  Delete budget
                                </button>
                              </div>
                            ))
                          )}
                        </div>
                      );
                    })}
                  </div>
                )}

                <button
                  type="button"
                  className="create-budget"
                  onClick={() => handleCreateBudgetPopup(category)}
                >
                  Create Budget
                </button>
              </div>
            );
          })
        )}

        {isCreateBudgetOpen && (
          <CreateBudgetPopup
            category={selectedCategory}
            subCategories={subCategories}
            onClose={() => {
              setIsCreateBudgetOpen(false);
              loadPageData();
            }}
          />
        )}

        {isEditBudgetOpen && (
          <EditBudgetPopup
            category={selectedCategory}
            budget={selectedBudget}
            subCategories={subCategories}
            onClose={() => {
              setIsEditBudgetOpen(false);
              loadPageData();
            }}
          />
        )}

        {isDeleteBudgetOpen && (
          <DeleteBudgetPopup
            budget={selectedBudget}
            onClose={() => {
              setIsDeleteBudgetOpen(false);
              loadPageData();
            }}
          />
        )}
      </div>
    </div>
  );
}
